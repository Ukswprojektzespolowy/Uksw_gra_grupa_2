import argparse
import atexit
from pathlib import Path
import signal
import socket
import sys
import time
from typing import Optional
import mediapipe as mp
import cv_config as config
import cv2

resolution = 1 / 20  # maksymalnie 20 klatek na sekunde


def read_config(config_path: str = "config", default_port: int = 6769) -> int:
    path = Path(config_path)
    if not path.exists():
        return default_port

    for line in path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line or line.startswith("#"):
            continue
        if line.lower().startswith("port:"):
            raw_val = line.split(":", 1)[1].strip()
            return int(raw_val)

    return default_port


class CVModule:
    """Monolityczny moduł wizyjny oparty na MediaPipe i komunikacji UDP na loopbacku."""
    def __init__(self, port: int) -> None:
        """Inicjalizuje porty UDP, gniazdo sieciowe, obsługę sygnałów oraz zamknięcie modułu."""
        self.host = "127.0.0.1"
        self.py_listen_port = port
        self.unity_listen_port = port + 1

        self.current_position_file: Optional[str] = None
        self._closed = False
        self.camera = None
        self.pose = None

        self.position_library: list = []
        self.sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
        self.sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        self.sock.bind((self.host, self.py_listen_port))
        self.sock.setblocking(False)

        atexit.register(self.close)
        for sig in (signal.SIGTERM, signal.SIGINT):
            try:
                signal.signal(sig, self._handle_signal)
            except ValueError:
                pass

    def _handle_signal(self, signum: int, frame) -> None:
        """Zamyka zasoby modułu po otrzymaniu sygnału systemowego i kończy działanie."""
        self.close()
        raise SystemExit(0)

    def devEnv(self) -> None:
        """Uruchamia środowisko testowo-deweloperskie bez pełnego projektu Unity."""
        camera = cv2.VideoCapture(config.CAMERA_INDEX, cv2.CAP_DSHOW)
        try:
            if not camera.isOpened():
                return

            while True:
                success, frame = camera.read()
                if not success:
                    break

                if config.MIRROR:
                    frame = cv2.flip(frame, 1)

                result = self.checkMediaPipePos(frame)
                cv2.putText(frame, str(result), (20, 40), cv2.FONT_HERSHEY_SIMPLEX, 1, (0, 255, 0), 2)
                cv2.imshow("Kamera", frame)

                key = cv2.waitKey(1) & 0xFF
                if key == ord("q") or key == 27:
                    break
                if cv2.getWindowProperty("Kamera", cv2.WND_PROP_VISIBLE) < 1:
                    break
                time.sleep(resolution)
        finally:
            camera.release()
            cv2.destroyAllWindows()

    def loadPositionLibrary(self, filename: Optional[str] = None):
        """Ustawia lub przełącza aktywny zbiór pozycji na podstawie nazwy pliku."""
        if filename:
            self.current_position_file = filename
        # TODO: actually load the position

    def checkMediaPipePos(self) -> str:
        """Zwraca etykietę pozycji rozpoznanej na podstawie danych z MediaPipe."""

    def checkMediaPipePos(self, frame=None):
        if frame is None:
            if self.camera is None:
                self.camera = cv2.VideoCapture(config.CAMERA_INDEX, cv2.CAP_DSHOW)
            success, frame = self.camera.read()
            if not success:
                raise RuntimeError("Nie udało się pobrać obrazu z kamery.")
            if config.MIRROR:
                frame = cv2.flip(frame, 1)

        if self.pose is None:
            model = Path(__file__).with_name(config.MODEL_FILE)
            options = mp.tasks.vision.PoseLandmarkerOptions(
                base_options=mp.tasks.BaseOptions(model_asset_path=str(model)),
                running_mode=mp.tasks.vision.RunningMode.VIDEO,
            )
            self.pose = mp.tasks.vision.PoseLandmarker.create_from_options(options)

        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
        result = self.pose.detect_for_video(image, int(time.monotonic() * 1000))
        if not result.pose_landmarks:
            return "none"

        points = result.pose_landmarks[0]
        if points[23].visibility < 0.5 or points[24].visibility < 0.5:
            return "none"

        hips_x = (points[23].x + points[24].x) / 2
        hips_y = (points[23].y + points[24].y) / 2
        shoulders_y = (points[11].y + points[12].y) / 2
        knees_y = (points[25].y + points[26].y) / 2

        if points[25].visibility > 0.5 and points[26].visibility > 0.5:
            if knees_y < config.JUMP_BORDER:
                return "podskok"
        if all(points[i].visibility > 0.5 for i in (11, 12, 25, 26)):
            if knees_y - hips_y < (hips_y - shoulders_y) * config.DUCK_BORDER:
                return "uchylenie"

        if hips_x < 1 / 3:
            return 1
        if hips_x < 2 / 3:
            return 2
        return 3

    def poll_unity_commands(self) -> None:
        """Odbiera z gniazda UDP polecenia z Unity i aktualizuje aktywny zbiór pozycji."""
        while True:
            try:
                data, _ = self.sock.recvfrom(4096)
            except BlockingIOError:
                break
            except OSError as ex:
                if getattr(ex, "winerror", None) == 10054:
                    break
                print(f"[cv] Socket recv error: {ex}", flush=True)
                break

            filename = data.decode("utf-8", errors="ignore").strip()
            if filename:
                self.loadPositionLibrary(filename)


    def send_pose_result(self, result: str) -> None:
        """Wysyła aktualnie wykrytą pozycję do Unity na port nasłuchu gry."""
        payload = str(result).encode("utf-8")
        self.sock.sendto(payload, (self.host, self.unity_listen_port))

    def close(self) -> None:
        """Zamyka gniazdo UDP i zwalnia zasoby modułu."""
        if self._closed:
            return
        self._closed = True
        if self.camera is not None:
            self.camera.release()
        if self.pose is not None:
            self.pose.close()
        cv2.destroyAllWindows()
        try:
            self.sock.close()
        except OSError:
            pass

    def run(self) -> int:
        """Uruchamia główną pętlę odbioru komend, detekcji pozycji i wysyłania wyników."""
        self.loadPositionLibrary()
        camera = cv2.VideoCapture(config.CAMERA_INDEX, cv2.CAP_DSHOW)
        try:
            self.poll_unity_commands()
            if not camera.isOpened():
                return
        
            while True:
                success, frame = camera.read()
                if not success:
                    break
        
                if config.MIRROR:
                    frame = cv2.flip(frame, 1)
        
                result = self.checkMediaPipePos(frame)
        
                self.send_pose_result(result)
                time.sleep(resolution)
        finally:
            camera.release()
            self.close()

        return 0


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--run", action="store_true", help="Run MediaPipe module")
    args = parser.parse_args()

    config_path = Path(__file__).with_name("config")
    if getattr(sys, "frozen", False):
        config_path = Path(sys.executable).with_name("config")
    elif not config_path.exists():
        config_path = Path(__file__).resolve().parents[1] / "Media Run" / "Assets" / "MediaPipe" / "config"
    port = read_config(config_path)
    module = CVModule(port=port)

    try:
        if args.run:
            return module.run()

        module.devEnv()
        return 0
    finally:
        module.close()


if __name__ == "__main__":
    sys.exit(main())
