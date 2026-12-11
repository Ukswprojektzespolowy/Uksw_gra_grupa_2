import argparse
import atexit
from pathlib import Path
import signal
import socket
import sys
import time
from typing import Optional
import mediapipe as mp
import numpy as np

resolution = 1 / 20  # 20Hz, adjust if needed
# Maybe actually check camera Hz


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

        self.position_library: list = []
        self.current_position_file: Optional[str] = None
        self._closed = False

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
        # Development and testing environment
        pass

    def loadPositionLibrary(self, filename: Optional[str] = None):
        """Ustawia lub przełącza aktywny zbiór pozycji na podstawie nazwy pliku."""
        if filename:
            self.current_position_file = filename
        # TODO: actually load the position

    def checkMediaPipePos(self) -> str:
        """Zwraca etykietę pozycji rozpoznanej na podstawie danych z MediaPipe."""
        # TODO
        return "Jump"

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
        payload = result.encode("utf-8")
        self.sock.sendto(payload, (self.host, self.unity_listen_port))

    def close(self) -> None:
        """Zamyka gniazdo UDP i zwalnia zasoby modułu."""
        if self._closed:
            return
        self._closed = True
        try:
            self.sock.close()
        except OSError:
            pass

    def run(self) -> int:
        """Uruchamia główną pętlę odbioru komend, detekcji pozycji i wysyłania wyników."""
        self.loadPositionLibrary()
        try:
            while True:
                self.poll_unity_commands()
                pos_result = self.checkMediaPipePos()
                self.send_pose_result(pos_result)
                time.sleep(resolution)
        except (KeyboardInterrupt, SystemExit):
            pass
        finally:
            self.close()

        return 0


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--run", action="store_true", help="Run MediaPipe module")
    args = parser.parse_args()

    port = read_config("config")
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