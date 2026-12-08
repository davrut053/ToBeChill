using ToBeChill.Contracts;
using UnityEngine;

namespace ToBeChill.Stimoli
{
    /// <summary>
    /// Mettilo sul GameObject di ogni stimolo escludibile (es. "Uccelli_Audio", "Farfalle").
    /// Se l'utente ha escluso quell'ID nel questionario, l'oggetto viene disattivato
    /// prima che la stanza diventi visibile.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SorgenteStimolo : MonoBehaviour
    {
        [Tooltip("ID dal CatalogoStimoli: uccelli, insetti, acqua, vento, campanelli, " +
                 "fruscio_foglie, farfalle, lucciole, pesci, stelle_cadenti")]
        public string idStimolo = CatalogoStimoli.Uccelli;

        public bool Escluso { get; private set; }

        public void Escludi(bool escludi)
        {
            Escluso = escludi;
            gameObject.SetActive(!escludi);
        }

        void OnValidate()
        {
            if (!CatalogoStimoli.Esiste(idStimolo))
                Debug.LogWarning($"[Stimoli] '{idStimolo}' su {name} non è nel CatalogoStimoli", this);
        }
    }
}
