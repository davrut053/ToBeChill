using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ToBeChill.Interfaccia.Persistence;
using ToBeChill.Interfaccia.Session;

namespace ToBeChill.Interfaccia.EditorTools
{
    /// <summary>
    /// Aggiunge RegistroModifiche all'oggetto Sessione e lo mette tra gli ascoltatori dell'ambiente.
    /// Menu: ToBeChill > UI > Aggiungi registro delle modifiche. Rieseguibile; passa da Undo.
    /// Menu: ToBeChill > UI > Apri cartella del registro, per trovare il file CSV.
    /// </summary>
    public static class RegistroModificheEditor
    {
        [MenuItem("ToBeChill/UI/Aggiungi registro delle modifiche")]
        public static void Aggiungi()
        {
            var sessione = Object.FindFirstObjectByType<SessioneUtente>(FindObjectsInactive.Include);
            if (sessione == null)
            {
                EditorUtility.DisplayDialog("ToBeChill",
                    "Manca l'oggetto Sessione.\nEsegui prima 'Crea Menu e collegamento al blocco Decisioni'.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Registro delle modifiche");
            int gruppoUndo = Undo.GetCurrentGroup();

            var registro = sessione.GetComponent<RegistroModifiche>();
            if (registro == null) registro = Undo.AddComponent<RegistroModifiche>(sessione.gameObject);

            var soRegistro = new SerializedObject(registro);
            soRegistro.FindProperty("sessione").objectReferenceValue = sessione;
            soRegistro.ApplyModifiedProperties();

            var soSessione = new SerializedObject(sessione);
            var ascoltatori = soSessione.FindProperty("ascoltatoriAmbiente");
            bool presente = false;
            for (int i = 0; i < ascoltatori.arraySize; i++)
                presente |= ascoltatori.GetArrayElementAtIndex(i).objectReferenceValue == registro;
            if (!presente)
            {
                ascoltatori.arraySize++;
                ascoltatori.GetArrayElementAtIndex(ascoltatori.arraySize - 1).objectReferenceValue = registro;
            }
            soSessione.ApplyModifiedProperties();

            Undo.CollapseUndoOperations(gruppoUndo);
            EditorSceneManager.MarkSceneDirty(sessione.gameObject.scene);
            Selection.activeGameObject = sessione.gameObject;
            Debug.Log($"[ToBeChill] Registro collegato. Il file sarà in: {registro.PercorsoFile}");
        }

        [MenuItem("ToBeChill/UI/Apri cartella del registro")]
        public static void ApriCartella()
        {
            string cartella = Application.persistentDataPath;
            if (!Directory.Exists(cartella)) Directory.CreateDirectory(cartella);
            EditorUtility.RevealInFinder(cartella);
        }
    }
}
