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

## Development
- It is recommended to open editor via 'Project.code-workspace'. But if only editing Unity scripts is planned it is fine to open different editor via double-clicking a script.
- To build only the python module click **Ctrl+Shift+P**, select "Tasks: Run Task" and run task "Build VCModule.exe"
- If executable python is run directly it runs devEnv function instead which should be used to test program without running full unity project.
- Assets/MediaPipe/config holds configuration of port which will be used. It also uses +1 port for communication Unity->Python
- Program supports keyboard controls and MediaPipe controls which can be toggled by a toggle on player asset in scene.
- CVModule takes some times to load after the game starts, but it'll be hidden later by main menu and loading screens.
- MapGenerator spawns random map segments assigned to it. They can be found under Assets/Prefabs
- PoseClient handles running CVModule and communicating with it.
- tag "obstacle" is used to detect collisions with objects.

## Testowanie kamery i ruchow

Z glownego folderu projektu uruchom w PowerShell:

```powershell
.\MediaPipe\.venv\Scripts\python.exe .\MediaPipe\cv_module.py
```

Srodek bioder wyznacza pas: lewa 1/3 obrazu to `1`, srodek `2`, prawa `3`.
Kucniecie zwraca `uchylenie` i ma pierwszenstwo przed pasem.
Brak sylwetki zwraca `none`. Kalibracja nie jest potrzebna.
Kamera powinna widziec ramiona, biodra i kolana, zeby wykryc kucniecie.
Przy niewidocznych kolanach nadal mozna wykrywac pas.
Czulosc kucniecia ustawia `DUCK_BORDER` w `cv_config.py`.
Podglad pokazuje wynik; `Q` lub `Esc` zamyka okno.

Unity uruchamia modul z `--run` i odbiera wyniki przez UDP.
Obecny `PlayerScript` nie wykonuje jeszcze zmiany pasa ani kucania.
Model `pose_landmarker_full.task` jest dolaczany do EXE podczas budowania.

Testy: `.\MediaPipe\.venv\Scripts\python.exe -m unittest discover -s MediaPipe`.
