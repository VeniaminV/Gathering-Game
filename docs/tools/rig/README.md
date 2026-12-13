# Character skeletons (v0.43)

The 24 humanoid character models (player, survivors, traders, raiders, mutants, bosses) carry a simple skeleton so
their arms and legs move. `Assets/Scripts/Gameplay/Limbs.cs` poses the bones in code from the hidden block rig's
arm and leg swings; nothing is keyframed.

Bones: `Hips > Spine > Chest > Head`, and on each side (`.L`/`.R`, the character's own left/right)
`UpperArm > LowerArm > Hand > Grip` (Grip: where a held thing sits, no mesh on it) under Chest, and
`UpperLeg > LowerLeg > Foot` under Hips.

## Re-rigging a model
Needs Blender's Python module (`pip install bpy`). Start from the model *without* a skeleton (the version before
v0.43, e.g. `git show 2c0874d:Assets/Resources/Models/Raider.fbx > Raider.fbx`):

    python3 autorig.py Raider.fbx out/Raider.fbx joints/Raider.json --dump out/Raider_found.json

- It finds the joints from the model's silhouette (crotch, knees, armpits, shoulders, elbows, wrists, neck). For
  odd shapes (hunched beasts, big bosses, things held out of the hand) `joints/<Name>.json` places them by hand,
  in Blender metres (x = the character's left, -y = front, z = up). `gridrender.py` draws a front and side view
  with a metre grid to read them off.
- Extras in the joints file: `propL`/`propR` capsules and `propboxL`/`propboxR` boxes for things that go with a
  hand (a lantern, a club, an anchor), `bodybox` for things that stay with the hips (a bag), `legcap` for a skirt.
- Weights: arms and legs by distance to their bones (sized by the limb's measured thickness), the body by its
  nearest torso bone, loose parts (crystals, eyes, buckles) as one piece, the same weights on both copies of a
  texture-seam point, and faces that join a hand or a shin straight to the body (where they touch) taken out.
- Check: `posetest.py out/Raider.blend out/Raider walk|punch|swing|windup` renders a pose,
  `stretch.py out/Raider.blend UpperArm.R 130` counts the edges a raised arm stretches,
  `verify.py <originals> <rigged> Raider` checks the size didn't change and every bone is there.
