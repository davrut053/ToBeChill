"""Regressioni del modulo AI, eseguibili senza webcam."""
import json
from pathlib import Path
import unittest
import numpy as np
from contracts.v12 import simula
import test_efficientnet as ai


class TestContratto(unittest.TestCase):
    def test_dominio(self):
        for v in np.linspace(-1.3, 1.3, 53):
            for a in np.linspace(-1.3, 1.3, 53):
                m = ai.CalcolatoreVAS().aggiorna([1] + [0]*7, [v, a], 0)
                V, A = min(1, max(-1, v)), min(1, max(-1, a))
                self.assertAlmostEqual(m["altered_state_score"], max(0, -V)*max(0, A))
                self.assertAlmostEqual(m["s_ipo"], max(0, -V)*max(0, -A))
                d = json.loads(ai.crea_messaggio(1, 0, 1, 1, True, m, False))
                self.assertTrue(simula.verifica(d))
                self.assertNotIn("s_ipo", d)

    def test_soglie_persistenza(self):
        for a, fascia in [(0.12499, "bassa"), (0.125, "moderata"),
                          (0.27499, "moderata"), (0.275, "alta"), (1, "alta")]:
            c = ai.CalcolatoreVAS()
            for i in range(11):
                m = c.aggiorna([1] + [0]*7, [-1, a], i/10)
                self.assertEqual(m["fascia_confermata"], fascia if i == 10 else None)

    def test_versione_formula(self):
        d = simula.pacchetto(1, 10, "ok")
        self.assertTrue(simula.verifica(d))
        self.assertFalse(simula.verifica(dict(d, schema_version="1.1")))
        self.assertFalse(simula.verifica(dict(d, altered_state_score=0.98)))
        self.assertFalse(simula.verifica(dict(d, arousal=1.1)))

    def test_casi(self):
        def controlla(x):
            if isinstance(x, dict):
                if "schema_version" in x:
                    self.assertTrue(simula.verifica(x), x)
                for valore in x.values():
                    controlla(valore)
            elif isinstance(x, list):
                for voce in x:
                    controlla(voce)
        casi = Path(simula.__file__).with_name("casi.json")
        controlla(json.loads(casi.read_text(encoding="utf-8")))


if __name__ == "__main__":
    unittest.main()
