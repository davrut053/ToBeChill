namespace ToBeChill.Decisioni
{
    // Controllo della grammatica JSON prima del mapping Newtonsoft.
    // Nessuna dipendenza aggiuntiva; profondita' limitata per sicurezza.
    internal sealed class JsonSintassi
    {
        private readonly string testo;
        private int i;

        private JsonSintassi(string testo)
        {
            this.testo = testo;
        }

        internal static bool Valida(string testo)
        {
            if (testo == null)
                return false;

            var p = new JsonSintassi(testo);
            p.Spazi();

            if (!p.Oggetto(1))
                return false;

            p.Spazi();
            return p.i == testo.Length;
        }

        private char Corrente =>
            i < testo.Length ? testo[i] : '\0';

        private void Spazi()
        {
            while (i < testo.Length &&
                   (Corrente == ' ' || Corrente == '\t' ||
                    Corrente == '\r' || Corrente == '\n'))
                i++;
        }

        private bool Prendi(char c)
        {
            if (i >= testo.Length || Corrente != c)
                return false;
            i++;
            return true;
        }

        private bool Oggetto(int livello)
        {
            if (livello > 32 || !Prendi('{'))
                return false;
            Spazi();
            if (Prendi('}'))
                return true;

            while (true)
            {
                if (!Stringa())
                    return false;
                Spazi();
                if (!Prendi(':'))
                    return false;
                Spazi();
                if (!Valore(livello + 1))
                    return false;
                Spazi();
                if (Prendi('}'))
                    return true;
                if (!Prendi(','))
                    return false;
                Spazi();
            }
        }

        private bool ArrayJson(int livello)
        {
            if (livello > 32 || !Prendi('['))
                return false;
            Spazi();
            if (Prendi(']'))
                return true;

            while (true)
            {
                if (!Valore(livello + 1))
                    return false;
                Spazi();
                if (Prendi(']'))
                    return true;
                if (!Prendi(','))
                    return false;
                Spazi();
            }
        }

        private bool Valore(int livello)
        {
            switch (Corrente)
            {
                case '{': return Oggetto(livello);
                case '[': return ArrayJson(livello);
                case '"': return Stringa();
                case 't': return Letterale("true");
                case 'f': return Letterale("false");
                case 'n': return Letterale("null");
                default: return Numero();
            }
        }

        private bool Letterale(string s)
        {
            if (testo.Length - i < s.Length ||
                string.CompareOrdinal(testo, i, s, 0, s.Length) != 0)
                return false;
            i += s.Length;
            return true;
        }

        private static bool Cifra(char c) => c >= '0' && c <= '9';

        private static bool Esadecimale(char c) =>
            Cifra(c) || (c >= 'a' && c <= 'f') ||
            (c >= 'A' && c <= 'F');

        private bool Numero()
        {
            Prendi('-');

            if (!Prendi('0'))
            {
                if (!Cifra(Corrente))
                    return false;
                while (Cifra(Corrente))
                    i++;
            }

            if (Prendi('.'))
            {
                if (!Cifra(Corrente))
                    return false;
                while (Cifra(Corrente))
                    i++;
            }

            if (Prendi('e') || Prendi('E'))
            {
                if (!Prendi('+'))
                    Prendi('-');
                if (!Cifra(Corrente))
                    return false;
                while (Cifra(Corrente))
                    i++;
            }

            return true;
        }

        private bool Stringa()
        {
            if (!Prendi('"'))
                return false;

            while (i < testo.Length)
            {
                char c = testo[i++];

                if (c == '"')
                    return true;
                if (c < 0x20)
                    return false;
                if (c != '\\')
                    continue;

                if (i == testo.Length)
                    return false;

                char escape = testo[i++];

                if (escape == 'u')
                {
                    for (int j = 0; j < 4; j++)
                    {
                        if (!Esadecimale(Corrente))
                            return false;
                        i++;
                    }
                }
                else if ("\"\\/bfnrt".IndexOf(escape) < 0)
                {
                    return false;
                }
            }

            return false;
        }
    }
}
