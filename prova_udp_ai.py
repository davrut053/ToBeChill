"""Simula la camera con una foto. Usa i veri thread, le reti ONNX e la porta UDP."""
import json
import socket
import subprocess
import sys
import time
from pathlib import Path
import cv2
import numpy as np
from contracts.v12.simula import verifica
import test_efficientnet as ai
import test_webcam

BASE = Path(__file__).resolve().parent


class CameraFoto:
    def __init__(self, frame):
        self.frame = frame

    def isOpened(self):
        return True

    def read(self):
        time.sleep(1 / 30)
        return True, self.frame.copy()

    def release(self):
        pass


def controlla():
    p = np.eye(8)[6]
    calcolo = ai.CalcolatoreVAS()
    m = calcolo.aggiorna(p, [-0.7, -0.5], 1)
    assert m["dominant_expression"] == "sadness" and m["altered_state_score"] == 0
    m2 = calcolo.aggiorna(p, [-0.7, 0.7], 1.35)
    assert np.isclose(m2["arousal"], 0.7 - 1.2 / np.e)
    assert calcolo.aggiorna(p, [-0.7, 0.7], 2)["arousal"] == 0.7
    assert calcolo.aggiorna(p, [-1, 1], 3)["altered_state_score"] == 1
    assert np.isclose(m["s_ipo"], 0.35)
    for flag, t, n, valido, metriche, stale in [
        ("ok", 1, 1, True, m, False), ("face_missing", 1, 0, False, None, False),
        ("multiple_faces", 1, 2, False, None, False), ("stale", 1, 1, True, m, True),
        ("low_quality", 1, 1, False, None, False),
        ("frame_unavailable", None, 0, False, None, False),
        ("invalid_metrics", 1, 1, True, None, False)
    ]:
        d = json.loads(ai.crea_messaggio(1, t, 2, n, valido, metriche, stale))
        assert verifica(d) and d["quality_flag"] == flag, d
    print("OK EMA, reset, S e 7 stati del protocollo")


def prova(foto):
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind(("127.0.0.1", 0))
        sock.settimeout(0.5)
        cmd = [sys.executable, str(Path(__file__).resolve()), "--foto", str(foto),
               "--unity", "--port", str(sock.getsockname()[1])]
        with subprocess.Popen(cmd, stdin=subprocess.PIPE, text=True, cwd=BASE) as processo:
            try:
                termine = time.monotonic() + 15
                validi = []
                ultimo = 0
                while time.monotonic() < termine and len(validi) < 21:
                    if processo.poll() is not None:
                        raise RuntimeError("Processo AI terminato in anticipo")
                    try:
                        d = json.loads(sock.recv(65535))
                    except socket.timeout:
                        continue
                    assert verifica(d) and d["sequence_id"] > ultimo, d
                    ultimo = d["sequence_id"]
                    if d["metrics_valid"]:
                        validi.append(d)
                assert len(validi) == 21, "Servono 21 pacchetti validi entro 15 s"
                durata = validi[-1]["sent_timestamp_unix_ms"] - validi[0]["sent_timestamp_unix_ms"]
                distinti = len({d["capture_timestamp_unix_ms"] for d in validi})
                print(f"OK UDP, 21 validi, {distinti} frame distinti, {20000/durata:.2f} Hz")
            finally:
                if processo.poll() is None:
                    try:
                        processo.communicate("STOP\n", timeout=5)
                    except subprocess.TimeoutExpired:
                        processo.kill()
                        raise
            assert processo.returncode == 0
            print("OK STOP, codice 0")


if __name__ == "__main__":
    if sys.argv[1:2] == ["--foto"]:
        frame = cv2.imread(sys.argv[2])
        if frame is None:
            raise SystemExit("Foto non leggibile")
        cv2.setNumThreads(1)
        test_webcam.apri_webcam = lambda indice: CameraFoto(frame)
        del sys.argv[1:3]
        sys.exit(ai.main())
    controlla()
    if len(sys.argv) > 1:
        prova(Path(sys.argv[1]).resolve())
    else:
        print("Per il test UDP aggiungi il percorso della foto come argomento.")
