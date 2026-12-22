# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

University mechanics practice (AA2, "DR Octopus"): a Unity project with a controllable multi-joint robot arm on a movable base. The player rotates the arm's joints, drives the base around, grabs boxes and drops them onto matching platforms to win. All kinematics (forward kinematics, joint constraints, rotations, collision clearance) are implemented by hand on top of a custom math library instead of Unity's built-in math or physics.

- Unity **6000.4.9f1** (Unity 6.4), Universal Render Pipeline 17.4.0, 2D feature set installed but the gameplay is 3D.
- There is no command-line build, test suite or linter: open the project in the Unity Editor and press Play. Unity generates the `.sln` / `.csproj` files; they are git-ignored.
- Scenes:
  - `Assets/Scenes/SampleScene.unity` is the only scene in the build settings, but it is still the empty 2D template (a camera and a 2D light). **No scene in the repo contains `MyRobotController`, `GrabLogic`, `ThirdPersonCamera` or `VictoryManager`**, so the player-controlled game has to be wired up in a scene before it can be played.
  - `Assets/AA2_Octopus/Scenes/IKTestScene.unity` is the IK test scene, with two arms and their targets already set up. Open it to try the IK arm.
- Code comments are partly in Spanish and Catalan.

## Way of working: plan first

For every request in this project, post a plan and wait for the user's approval before writing or changing any project file.

## Core rule: use the custom math library, not Unity math

Gameplay and kinematics code must use the types in `Assets/Scripts/Math/` rather than `Vector3`, `Quaternion`, `Mathf` or `System.Math`. This is a requirement of the assignment. Exceptions: editor-only scene-building code, and `FABRIK.cs`, which still uses `Vector3` and does not follow the rule. Do not copy its style.

- `MyMath`: constants (`PI`, `Deg2Rad`, `Rad2Deg`, `Epsilon`) and hand-written `Sqrt`, `Sin`, `Cos`, `Tan`, `Atan`, `Atan2`, `Acos`, `Asin`, `Floor`, `Clamp`, `Min`, `Max`, `Abs`, `WrapAngle`.
- `MyVector2`, `MyVector3`: structs with operators, `Dot`, `Cross`, `Magnitude`, `Normalized`, `Distance`, unit vectors.
- `MyQuaternion`: struct `(w, x, y, z)`. `new MyQuaternion(axis, angle)` builds from axis + angle in **radians** (half-angle internally); the axis must already be normalized. `Multiply(a, b)`, `Conjugate`, `Normalize`, `ScalarProduct`, `IdentityQuaternion()`.
- `Rotation2D` (matrix and complex-number rotation), `Rotation3D` (`MatrixRot`, `QuaternionRot(p, angle, axis)`, `QuaternionRot(p, q)`), `Complex`.
- `Interpolation.SLERP`: does not negate a quaternion to take the shortest path when the dot product is negative.
- `SwingTwist`: decomposes `q = q_swing * q_twist` with **Z as the twist axis**; converts swing to/from 2D swing coordinates.
- `UnityConversion`: extension methods `ToMyVector3()`, `ToMyQuaternion()`, `ToUnity()`. Unity types should only appear at the boundary (reading/writing `Transform.position` / `rotation`, `LineRenderer`, etc.).

Angles are stored internally in radians; inspector-facing fields are usually in degrees and converted with `MyMath.Deg2Rad`.

## Architecture

### Robot (`Assets/Scripts/CreateRobot/`)
`MyRobotController` is the main gameplay component. Each frame in `Update()`:
1. `HandleInput()` selects a joint (Left/Right arrows or mouse buttons; selected joint gets `_selectedMaterial`) and changes its target angle (Up/Down arrows, mouse wheel), clamped by a `Hinge2d` per joint.
2. `GrabInput()` toggles the hand's `BoxCollider` with Space; disabling it calls `GrabLogic.ReleasObject()`.
3. `HandleBaseMovement()` moves the base with WASD relative to the camera's horizontal forward/right.
4. `ApplyChain()` rebuilds the pose from scratch: it resets every joint to its rest position plus `baseOffset`, then for each joint builds a quaternion around `localAxes[i]` (rotated by the accumulated parent rotation) and calls `FK.ApplyFK`.
5. Collision handling is "move, then revert": `MinClearance()` is computed before and after both the base move and the joint move; if clearance becomes negative and worse, the step is undone. Clearance uses signed distance to oriented boxes (`obstacles`, using each box's `lossyScale` as its size), spheres at joints (`jointRadius`), samples along links (`linkRadius`, `sampleStep`), carried objects under the hand, and the floor (`floorHeight`).
6. `UpdateVisualLinks()` updates `LineRenderer`s that draw the bones (created at runtime in `CreateLinks`).

Parallel lists (`_joints`, `localAxes`, `minDegrees`, `maxDegrees`, and the private angle lists) are indexed by joint; missing entries are filled with defaults (Z axis, -90..90 degrees) in `InitializeJoints()`.

`GrabLogic` sits on the hand: on trigger enter with an object on **layer 6**, it parents the object to the hand and disables its gravity (the object needs a `Rigidbody`). Layer 6 has no name in `TagManager.asset`; `ReleasObject()` un-parents it and re-enables gravity.

### Kinematics and joints (`Assets/Scripts/`)
- `FK` (static): `ApplyFK(joints, axis, angle, pivotIndex)` and `ApplyFK(joints, quaternion, pivotIndex)` rotate every joint after the pivot around the pivot's position. Positions are written directly to transforms; joint transform rotations are not used.
- `Hinge2d`: 1-DOF angle limits (`AngleConstraint`) in radians. Constructor order is `(maxAngle, minAngle)`.
- `BallAndSocket`: swing-cone + twist-range constraint built on `SwingTwist`.
- `FABRIK`: position-only FABRIK IK (`Forward()` from the target back to the root, `Bacward()` from the root out to the tip) that moves `Joints` towards `target`. It has no joint limits, uses Unity's `Vector3`, and is not used in any scene. `countIterations` is never reset, so it stops for good after `maxIterations` iterations in total. It is separate from `RobotArmIKController`, which uses gradient descent.
- `FK1` and `TestJoint`: earlier standalone exercises (SLERP-animated hinge chain, one-shot ball-and-socket test), kept as references.

### IK arm (`Assets/AA2_Octopus/`)
Separate from `MyRobotController`: an arm that follows a target automatically, with its own test scene.
- `IK/RobotArmIKController`: gradient-descent IK. `_joints` runs from root to tip, so there is one fewer angle than joints. Each frame:
  1. `SolveIK()` minimises squared tip-to-target distance over `targetAngles`, using a central-difference gradient. Steps are capped by `maxStepDegrees` and clamped by each joint's `Hinge2d`; a step that raises the cost is reverted and the learning rate halved. With no active target it returns to `restDegrees`.
  2. `MoveAngles()` moves `currentAngles` towards `targetAngles` (`MaxAngularSpeed` or `Slerp`).
  3. `ApplyChain()` writes joint positions and, if `rotateJointTransforms` is on, rotations. This differs from `FK`, which only writes positions.
  4. `UpdateReachState()` updates `TargetReached` / `DistanceToTarget` and fires `onTargetReached` / `onTargetLost`; `releaseFactor` adds hysteresis.
- Its `ForwardKinematics()` works on angle lists without touching transforms, so the solver can evaluate it repeatedly. It does not use `FK.ApplyFK`. Link offsets are captured from the scene pose in `Start()`. An optional `armBase` makes the arm follow a moving base. It has no obstacle avoidance.
- `Test/IKTargetMover`: test controls. Tab selects a target, WASD moves it in X/Z, Q/E moves it down/up, T toggles the arm's target. `_targets[i]` pairs with `_arms[i]`.
- `Editor/IKTestSceneBuilder`: menu **AA2_Octopus > Crear escena de prueba IK** generates `Assets/AA2_Octopus/Scenes/IKTestScene.unity` with a 4-joint and a 6-joint arm. Re-running it overwrites that scene, so make lasting changes in the builder. It also adds a 3D renderer (`Settings/IK3DRenderer.asset`) to the active URP asset. The default renderer is still the 2D one, so a new 3D scene's camera must select the 3D renderer. The builder does not add the scene to the build settings.

### Spider-Man (`Assets/AA2_Octopus/Spiderman/`)
A capsule that moves by itself, meant as a moving target for the IK arms.
- `SpidermanController`: moves back and forth between `pointA` and `pointB` at constant `speed`, also in the air. After each landing it waits a random time between `minJumpTime` and `maxJumpTime`, then does a single or a double jump (`doubleJumpChance`). Jumps are vertical shots integrated by hand (`v0 = sqrt(2 * gravity * jumpHeight)`); the second impulse comes at the first apex. No `Rigidbody`. `pointA` and `pointB` mark the path of the capsule's centre and must not be its children.
- Random numbers come from C#'s `System.Random` (written in full), not `UnityEngine.Random`.
- `Editor/SpidermanSceneBuilder` (in `Assets/AA2_Octopus/Editor/`): menu **AA2_Octopus > Añadir Spider-Man** adds the capsule and its two points to the open scene and does not save it. Re-running the IK test scene builder removes them, so run this menu again afterwards. To make an arm chase him, assign the capsule to the arm's `target`.

### Game flow
- `ThirdPersonCamera`: orbit camera following a target (mouse yaw/pitch, locked cursor, smoothed pivot), built with `MyQuaternion`.
- `VictoryManager`: `boxes[i]` must rest on `platforms[i]` (inside the platform's X/Z extents, at resting height within `heightTolerance`, and with no parent at all: `box.parent` must be null, so boxes must sit at the scene root, not under a grouping object). On win it disables the robot and camera, unlocks the cursor and shows `winPanel`; `PlayAgain()` reloads the active scene.

## Working notes
- Input uses the legacy `UnityEngine.Input` API even though the Input System package and `InputSystem_Actions.inputactions` exist; "Active Input Handling" is set to Both in Player settings; switching it to the new Input System only would break the controls.
- Most references (`_joints`, `obstacles`, `Hand`, materials, `boxes`/`platforms`) are set in the scene inspector, so renaming serialized fields will lose scene data unless `[FormerlySerializedAs]` is used.
- When adding a script, Unity generates its `.meta` file; commit both. `Library/`, `Temp/`, `Logs/`, `UserSettings/` are generated and ignored.
