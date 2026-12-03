# Media Run

Unity game controlled by body movement, using a MediaPipe Python module.

## Prerequisites

- Unity (open the `Media Run` folder via Unity Hub)
- Visual Studio Code
- Python 3.9 (`py -3.9` must work)

## Getting started

1. Open `Project.code-workspace` in VS Code.
2. Run the default build task (**Ctrl+Shift+B**, "Build Unity + CVModule").
3. Work on the project.

The build creates the Python venv, installs dependencies and builds `CVModule.exe` into `Media Run/Assets/MediaPipe`. Close Unity Play mode before building, or the exe will be locked.
