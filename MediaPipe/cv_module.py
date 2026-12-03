import argparse
import sys


def sample_cv_action(message: str = "Hello from CVModule.exe!") -> None:
    """Exposed entry function that prints to stdout for Unity to capture."""
    print(message, flush=True)


def verify_mediapipe() -> bool:
    """Prove MediaPipe is bundled correctly: import it, load a model, run inference."""
    try:
        import numpy as np
        import mediapipe as mp
        print(f"[check] mediapipe {mp.__version__} imported", flush=True)

        with mp.solutions.pose.Pose(static_image_mode=True, model_complexity=0) as pose:
            print("[check] Pose model loaded", flush=True)
            blank = np.zeros((128, 128, 3), dtype=np.uint8)
            pose.process(blank)
            print("[check] Pose inference ran", flush=True)

        print("MEDIAPIPE OK", flush=True)
        return True
    except Exception as ex:
        print(f"MEDIAPIPE FAILED: {type(ex).__name__}: {ex}", flush=True)
        return False


def main() -> int:
    parser = argparse.ArgumentParser(description="MediaPipe CV helper executable")
    parser.add_argument("--run-sample", action="store_true", help="Run sample output")
    parser.add_argument("--message", default="CVModule initialized and running.", help="Log message")
    args = parser.parse_args()

    if args.run_sample:
        sample_cv_action(args.message)
    else:
        sample_cv_action("CVModule started with default arguments.")

    return 0 if verify_mediapipe() else 1


if __name__ == "__main__":
    sys.exit(main())