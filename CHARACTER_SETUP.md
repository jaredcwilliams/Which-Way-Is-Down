# Gas mask player setup

The project already includes the configured player prefab at `Assets/Prefabs/Player.prefab`. Its `Gas Mask Visual` child uses the `Ch35_nonPBR.fbx` model, and its Animator uses `GasMaskAnimator.controller`. You do not need to run a setup command after opening the project.

1. Install Git LFS, then run `git lfs pull` in the repository after checking out or pulling the character branch. The FBX models and PNG textures are stored in Git LFS.
2. Open the project in Unity 6.5 and let asset import finish. Open `Assets/Scenes/AndriaPrototype.unity` to test the existing player, or drag `Assets/Prefabs/Player.prefab` into another scene.
3. If the character is invisible, check that `Assets/Characters/Gas Mask/Ch35_nonPBR.fbx` is a real model file (about 136 MiB), not a short Git LFS pointer. The optional **Tools > Character > Set Up Gas Mask Animations** command now checks the imported model and clips and repairs an empty `Gas Mask Visual` in the player prefab. It never writes to the FBX file.

Do not add a second FBX character under the player. The player prefab already contains the visual and animation references.
