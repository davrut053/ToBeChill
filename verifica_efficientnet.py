"""Eseguire dalla repository accanto a test_efficientnet.py e contracts/v12/simula.py."""
import json
import socket
import subprocess
import sys
import time
from pathlib import Path

from contracts.v12.simula import verifica

BASE = Path(__file__).resolve().parent
DURATA = 30


def ricevi(sock, processo, termine):
    while time.monotonic() < termine:
        if processo.poll() is not None:
            raise RuntimeError(f"Python AI terminato in anticipo: codice {processo.returncode}")
        sock.settimeout(min(0.25, max(0.001, termine - time.monotonic())))
        try:
            raw = sock.recv(65535)
        except socket.timeout:
            continue
        arrivo = time.time_ns() // 1_000_000
        yield json.loads(raw), arrivo


def prova(sock, processo):
    print("Attendo il primo volto valido (massimo 30 s)...", flush=True)
    for d, _ in ricevi(sock, processo, time.monotonic() + 30):
        if verifica(d) and d["metrics_valid"]:
            break
    else:
        print("NON VERIFICATO: nessun volto valido entro 30 s.")
        return
    print(f"Volto rilevato. Resta inquadrato per {DURATA} s.", flush=True)
    acquisizioni = set()
    latenza_ok = misurabili = errori = totale = 0
    precedente = d["sequence_id"]
    for d, arrivo in ricevi(sock, processo, time.monotonic() + DURATA):
        totale += 1
        if not verifica(d) or d["sequence_id"] <= precedente:
            errori += 1
            continue
        precedente = d["sequence_id"]
        t = d["capture_timestamp_unix_ms"]
        if t is not None:
            misurabili += 1
            latenza_ok += 0 <= arrivo - t <= 500
        if d["metrics_valid"]:
            acquisizioni.add(t)
    hz = len(acquisizioni) / DURATA
    print(f"Schema e ordine: {errori} errori su {totale} pacchetti ricevuti.")
    print(f"Frame validi distinti ricevuti: {len(acquisizioni)} ({hz:.2f} Hz). Obiettivo: almeno 10 Hz.")
    if misurabili:
        print(f"Latenza locale entro 500 ms: {100*latenza_ok/misurabili:.1f}% di {misurabili} pacchetti con timestamp. Obiettivo: almeno 95%.")
    else:
        print("Latenza non misurabile.")


def main():
    if input("Autorizzi questa prova con la webcam? [s/n] ").strip().lower() != "s":
        print("Consenso rifiutato. Processo AI non avviato.")
        return
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as sock:
        sock.bind(("127.0.0.1", 0))
        cmd = [sys.executable, str(BASE / "test_efficientnet.py"), "--unity",
               "--port", str(sock.getsockname()[1])]
        with subprocess.Popen(cmd, stdin=subprocess.PIPE, text=True) as processo:
            try:
                prova(sock, processo)
            finally:
                if processo.poll() is None:
                    try:
                        processo.stdin.write("STOP\n")
                        processo.stdin.flush()
                        codice = processo.wait(timeout=5)
                        print(f"Arresto con STOP: codice {codice} (atteso 0).")
                    except (BrokenPipeError, subprocess.TimeoutExpired, OSError):
                        print("Arresto regolare non verificato. Termino il processo di prova.")
                        processo.kill()
                        processo.wait()


if __name__ == "__main__":
    main()

