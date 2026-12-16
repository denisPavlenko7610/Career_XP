# AGENTS.md: UnityTemplates

This folder is a mount point. The `Runtime` and `Editor` folders inside it are directory junctions to
`../UnityTemplates/Assets/UnityTemplates`, created by `../UnityTemplates/Tools/Link-UnityTemplates.ps1` from the list in
`UnityTemplates.txt` in the project root.

- Only the `.meta` files and this file are committed. The junction contents are ignored by Git.
- Do not edit linked sources from this project unless you intend to change the shared library for every game.
- To add or remove a module: edit `UnityTemplates.txt`, close Unity, run the script from the project root, reopen Unity.
- A fresh checkout needs the same script run once, with `UnityTemplates` cloned next to this project.
- Never install the same module through the Package Manager at the same time.
- Read the module `README.md` before first use. Gameplay and Application code never reference these assemblies.
