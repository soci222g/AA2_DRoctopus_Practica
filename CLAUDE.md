# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

University mechanics practice (AA2, "DR Octopus"): a Unity project with a controllable multi-joint robot arm on a movable base. The player rotates the arm's joints, drives the base around, grabs boxes and drops them onto matching platforms to win. All kinematics (forward kinematics, joint constraints, rotations, collision clearance) are implemented by hand on top of a custom math library instead of Unity's built-in math or physics.

- Unity **6000.0.58f2** (Unity 6), Universal Render Pipeline 17.0.4, 2D feature set installed but the gameplay is 3D.
- Solution: `My project.sln` (Visual Studio / Rider). There is no command-line build, test suite or linter: open the project in the Unity Editor and press Play.
- Single scene in build settings: `Assets/Scenes/SampleScene.unity`.
- Code comments are partly in Spanish.

## Core rule: use the custom math library, not Unity math

Gameplay and kinematics code must use the types in `Assets/Scripts/Math/` rather than `Vector3`, `Quaternion`, `Mathf` or `System.Math`. This is a requirement of the assignment and is followed throughout the codebase.

- `MyMath`: constants (`PI`, `Deg2Rad`, `Rad2Deg`, `Epsilon`) and hand-written `Sqrt`, `Sin`, `Cos`, `Tan`, `Atan`, `Atan2`, `Acos`, `Asin`, `Floor`, `Clamp`, `Min`, `Max`, `Abs`, `WrapAngle`.
- `MyVector2`, `MyVector3`: structs with operators, `Dot`, `Cross`, `Magnitude`, `Normalized`, `Distance`, unit vectors.
- `MyQuaternion`: struct `(w, x, y, z)`. `new MyQuaternion(axis, angle)` builds from axis + angle in **radians** (half-angle internally). `Multiply(a, b)`, `Conjugate`, `Normalize`, `ScalarProduct`, `IdentityQuaternion()`.
- `Rotation2D` (matrix and complex-number rotation), `Rotation3D` (`MatrixRot`, `QuaternionRot(p, angle, axis)`, `QuaternionRot(p, q)`), `Complex`.
- `Interpolation.SLERP`.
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

`GrabLogic` sits on the hand: on trigger enter with an object on **layer 6**, it parents the object to the hand and disables its gravity; `ReleasObject()` un-parents it and re-enables gravity.

### Kinematics and joints (`Assets/Scripts/`)
- `FK` (static): `ApplyFK(joints, axis, angle, pivotIndex)` and `ApplyFK(joints, quaternion, pivotIndex)` rotate every joint after the pivot around the pivot's position. Positions are written directly to transforms; joint transform rotations are not used.
- `Hinge2d`: 1-DOF angle limits (`AngleConstraint`) in radians. Constructor order is `(maxAngle, minAngle)`.
- `BallAndSocket`: swing-cone + twist-range constraint built on `SwingTwist`.
- `FK1` and `TestJoint`: earlier standalone exercises (SLERP-animated hinge chain, one-shot ball-and-socket test), kept as references.

### Game flow
- `ThirdPersonCamera`: orbit camera following a target (mouse yaw/pitch, locked cursor, smoothed pivot), built with `MyQuaternion`.
- `VictoryManager`: `boxes[i]` must rest on `platforms[i]` (inside the platform's X/Z extents, at resting height within `heightTolerance`, and not parented to the hand). On win it disables the robot and camera, unlocks the cursor and shows `winPanel`; `PlayAgain()` reloads the active scene.

## Working notes
- Input uses the legacy `UnityEngine.Input` API even though the Input System package and `InputSystem_Actions.inputactions` exist; "Active Input Handling" is set to Both in Player settings; switching it to the new Input System only would break the controls.
- Most references (`_joints`, `obstacles`, `Hand`, materials, `boxes`/`platforms`) are wired in the scene inspector, so renaming serialized fields will lose scene data unless `[FormerlySerializedAs]` is used.
- When adding a script, Unity generates its `.meta` file; commit both. `Library/`, `Temp/`, `Logs/`, `UserSettings/` are generated and ignored.
