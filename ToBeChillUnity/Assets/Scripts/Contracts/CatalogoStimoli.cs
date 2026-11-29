using System;

namespace ToBeChill.Contracts
{
    // PROPOSTA del blocco 4 da concordare con il blocco 3 (questionario) e il blocco 2.
    // Gli ID sono le stringhe che viaggiano in Preferenze(..., stimoliEsclusi) e in
    // IAmbiente.Esclusioni(...). Le etichette tradotte della GUI restano nel blocco 3.
    public static class CatalogoStimoli
    {
        public const string Uccelli       = "uccelli";        // canto di uccelli (audio) e uccelli visibili
        public const string Insetti       = "insetti";        // grilli, api, ronzii
        public const string Acqua         = "acqua";          // ruscello, fontana, gocce
        public const string Vento         = "vento";          // raffiche e fruscio forte
        public const string Campanelli    = "campanelli";     // campanelli a vento, gong
        public const string FruscioFoglie = "fruscio_foglie"; // foglie mosse, rami
        public const string Farfalle      = "farfalle";       // farfalle animate
        public const string Lucciole      = "lucciole";       // particelle luminose in movimento
        public const string Pesci         = "pesci";          // carpe koi nello stagno
        public const string StelleCadenti = "stelle_cadenti"; // scie luminose improvvise

        public static readonly string[] Tutti =
        {
            Uccelli, Insetti, Acqua, Vento, Campanelli,
            FruscioFoglie, Farfalle, Lucciole, Pesci, StelleCadenti
        };

        public static bool Esiste(string id) => id != null && Array.IndexOf(Tutti, id) >= 0;
    }
}
