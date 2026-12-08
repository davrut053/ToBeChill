using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ToBeChill.Interfaccia.UI
{
    /// <summary>Una riga dell'elenco profili salvati (avatar con iniziale, nome, ultimo accesso).</summary>
    public class ProfiloVoceUI : MonoBehaviour
    {
        [SerializeField] private Button pulsante;
        [SerializeField] private TMP_Text txtIniziale;
        [SerializeField] private TMP_Text txtNome;
        [SerializeField] private TMP_Text txtDettaglio;

        public void Imposta(string nome, string dettaglio, Action alClick)
        {
            txtNome.text = nome;
            txtDettaglio.text = dettaglio;
            txtIniziale.text = string.IsNullOrEmpty(nome) ? "?" : nome.Substring(0, 1).ToUpperInvariant();

            pulsante.onClick.RemoveAllListeners();
            pulsante.onClick.AddListener(() => alClick?.Invoke());
        }
    }
}
