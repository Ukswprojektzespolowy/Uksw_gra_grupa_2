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
    def __init__(self, port: int) -> None:
        self.host = "127.0.0.1"
        self.py_listen_port = port
        self.unity_listen_port = port + 1

        self.current_position_file: Optional[str] = None
        self._closed = False
        self.camera = None
        self.pose = None
        self.base_hips_y = None
        self.base_feet_y = None
        self.is_jumping = False
        self.current_lane = 2
        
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
        self.close()
        raise SystemExit(0)

    def devEnv(self) -> None:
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
        if filename:
            self.current_position_file = filename
        # TODO: actually load the position

    # Rozpoznaje ruch i pozycje gracza 
    def checkMediaPipePos(self, frame=None):
        if frame is None:
            if self.camera is None:
                self.camera = cv2.VideoCapture(config.CAMERA_INDEX, cv2.CAP_DSHOW)
            success, frame = self.camera.read()
            if not success:
                raise RuntimeError("Blad kamery.")
            if config.MIRROR:
                frame = cv2.flip(frame, 1)

        if self.pose is None:
            model = Path(__file__).with_name(config.MODEL_FILE)
            options = mp.tasks.vision.PoseLandmarkerOptions(
                base_options=mp.tasks.BaseOptions(model_asset_path=str(model)),
                running_mode=mp.tasks.vision.RunningMode.VIDEO,
            )
            self.pose = mp.tasks.vision.PoseLandmarker.create_from_options(options)
        # Obrazu z BGR -OpenCV na RGB -MediaPipe
        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
        image = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)
        # Tworzenie szkieletu osoby (result),  pointer czasu kolejnej klatki podawany jest w milisekundach
        result = self.pose.detect_for_video(image, int(time.monotonic() * 1000))
        if not result.pose_landmarks:
            return "none"

        points = result.pose_landmarks[0]
        # Sprawdzenie widocznosci lewego i prawego biodra
        if points[23].visibility < 0.5 or points[24].visibility < 0.5:
            return "none"

        #liczenie srodka bioder (znormalizowane wzgleem wymiaru obrazu)
        hips_x = (points[23].x + points[24].x) / 2
        hips_y = (points[23].y + points[24].y) / 2

        # Wykrywanie skoku (jesli sa wykryte kostki)
        if all(points[i].visibility > 0.5 for i in (27, 28)):

            #liczenie srodka kostek
            feet_y = (points[27].y + points[28].y) / 2

            # Kalibracja pozycji poczatkowej
            if self.base_hips_y is None:
                self.base_hips_y = hips_y
                self.base_feet_y = feet_y

            # Obliczanie przesuniecia bioder i kostek
            hips_up = self.base_hips_y - hips_y
            feet_up = self.base_feet_y - feet_y

            # Wykrywanie ladawania po skoku
            if feet_up < config.FEET_BORDER / 2:
                self.is_jumping = False

            # Wykrywanie podskoku
            elif (hips_up > config.JUMP_BORDER and
                  feet_up > config.FEET_BORDER):

                #informacja dla Unity
                if not self.is_jumping:
                    self.is_jumping = True
                    return "podskok"

        # Wykrywanie kucniecia
        if all(points[i].visibility > 0.5 for i in (11, 12, 25, 26)):

            shoulders_y = (points[11].y + points[12].y) / 2
            knees_y = (points[25].y + points[26].y) / 2

            if knees_y - hips_y < (hips_y - shoulders_y) * config.DUCK_BORDER:
                return "uchylenie"

        # Wykrywanie pasa
        return self.detect_lane(hips_x)

    # wykrywanie pasa, z ograniczeniem zmiany na granicach toru
    def detect_lane(self, hips_x):

        margin = config.LANE_MARGIN

        if hips_x < 1 / 3 - margin:
            self.current_lane = 1

        elif hips_x > 2 / 3 + margin:
            self.current_lane = 3

        elif 1 / 3 + margin < hips_x < 2 / 3 - margin:
            self.current_lane = 2

        return self.current_lane

    def poll_unity_commands(self) -> None:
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

    def send_pose_result(self, result) -> None:
        payload = str(result).encode("utf-8")
        self.sock.sendto(payload, (self.host, self.unity_listen_port))

    def close(self) -> None:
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
    # Glowna petla przetwarzania obrazu i komunikacji z Unity
    def run(self) -> int:
        self.loadPositionLibrary()
        camera = cv2.VideoCapture(config.CAMERA_INDEX, cv2.CAP_DSHOW)

        try:
            if not camera.isOpened():
                return 1
            while True:
                self.poll_unity_commands()
                success, frame = camera.read()
                if not success:
                    break
                if config.MIRROR:
                    frame = cv2.flip(frame, 1)
                result = self.checkMediaPipePos(frame)
                self.send_pose_result(result)
                # Ograniczenie czestotliwosci przetwarzania klatek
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
