# Contributing to FAULTLINE

Thank you for contributing to **FAULTLINE** (*Anomalies of the Severed Bureau*).

## Branching & Commits
- Create feature branches from `main` (e.g. `feat/wall-run-polish`, `fix/drone-aim`).
- Use [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `chore:`, `docs:`).

## Local Verification Before Pushing
1. Validate JSON manifest: `python3 -m json.tool Packages/manifest.json > /dev/null`
2. Validate Blender script: `python3 -m py_compile Tools/Blender/generate_assets.py`
3. Validate website JS: `node --check website/app.js`
4. In Unity 6, run **FAULTLINE → Build Playable Atrium Scene** and verify zero Console errors.
