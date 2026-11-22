"""Simulatore di contratto. Richiede soltanto Python 3.8 o successivo."""
import argparse
import json
import math
import socket
import time

CLASSI = "neutral happiness surprise sadness anger disgust fear contempt".split()
INDICATORI = ("valence", "arousal", "altered_state_score", "dominant_expression", "max_model_probability")
FLAGS = {
    "ok": (True, True), "face_missing": (False, False),
    "multiple_faces": (False, False), "frame_unavailable": (False, False),
    "low_quality": (True, False), "invalid_metrics": (True, False), "stale": (False, False),
}

def pacchetto(n, ora, qualita):
    valido = qualita == "ok"
    dati = dict(schema_version="1.1", sequence_id=n,
                capture_timestamp_unix_ms=None if qualita == "frame_unavailable" else ora,
                sent_timestamp_unix_ms=ora, tracking_valid=FLAGS[qualita][0],
                metrics_valid=valido, quality_flag=qualita)
    valori = (-0.7, 0.7, 0.98, "anger", 1.0) if valido else (None,) * 5
    dati.update(zip(INDICATORI, valori))
    return dati

def verifica(d):
    if type(d) is not dict or set(d) != set(pacchetto(1, 1, "ok")):
        return False
    flag = d["quality_flag"]
    if type(flag) is not str or flag not in FLAGS or d["schema_version"] != "1.1":
        return False
    for k in ("sequence_id", "sent_timestamp_unix_ms"):
        if type(d[k]) is not int or not 1 <= d[k] <= 2**63-1:
            return False
    t = d["capture_timestamp_unix_ms"]
    if flag == "frame_unavailable":
        if t is not None:
            return False
    elif type(t) is not int or not 0 <= t <= d["sent_timestamp_unix_ms"]:
        return False
    if any(type(d[k]) is not bool for k in ("metrics_valid", "tracking_valid")):
        return False
    if (d["tracking_valid"], d["metrics_valid"]) != FLAGS[flag]:
        return False
    if flag != "ok":
        return all(d[k] is None for k in INDICATORI)
    for k, minimo in (("valence",-1), ("arousal",-1), ("altered_state_score",0), ("max_model_probability",0)):
        v = d[k]
        if type(v) not in (float,int) or not minimo <= v <= 1:
            return False
    return d["dominant_expression"] in CLASSI and math.isclose(
        d["altered_state_score"], 2*max(0,-d["valence"])*max(0,d["arousal"]), abs_tol=0.0002)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("modo", choices=["invia","ricevi"])
    parser.add_argument("--porta", type=int, default=5055)
    args = parser.parse_args()
    indirizzo = ("127.0.0.1", args.porta)
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        if args.modo == "invia":
            for n, flag in enumerate(["ok"]*25 + ["face_missing"]*8 + ["ok"]*20, 1):
                dati = pacchetto(n, time.time_ns()//1000000, flag)
                sock.sendto(json.dumps(dati).encode("utf-8"), indirizzo)
                time.sleep(0.1)
            return
        sock.bind(indirizzo)
        print("In ascolto su", indirizzo, "· Ctrl+C per uscire", flush=True)
        precedente = 0
        while True:
            raw, _ = sock.recvfrom(65535)
            try:
                dati = json.loads(raw.decode("utf-8"))
                if not verifica(dati):
                    raise ValueError("schema")
                if dati["sequence_id"] <= precedente:
                    raise ValueError("ordine")
                t = dati["capture_timestamp_unix_ms"]
                ora = time.time_ns()//1000000
                if t is not None and not 0 <= ora-t <= 500:
                    raise ValueError("freschezza")
                precedente = dati["sequence_id"]
                print(precedente, dati["quality_flag"], dati["altered_state_score"], flush=True)
            except (ValueError, UnicodeError) as exc:
                print("Scartato:", exc, flush=True)

if __name__ == "__main__":
    main()
