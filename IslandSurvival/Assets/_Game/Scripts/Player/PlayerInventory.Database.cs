using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace IslandSurvival.Player
{
    public sealed partial class PlayerInventory
    {
        [SerializeField] private bool useDatabase = true;
        [SerializeField] private string databaseUrl = "http://127.0.0.1:8010";
        [SerializeField] private string databaseWorld = "test-island";
        [SerializeField] private string databasePlayer = "local-player";
        [SerializeField] private string databaseToken = "local-survival-test";
        private bool databaseReady, databaseBusy;
        private long databaseRevision;
        private bool Authenticated => IslandSurvival.UI.LocalSession.Active;
        private string DatabaseEndpoint => Authenticated ? databaseUrl.TrimEnd('/') + "/v2/saves/" + UnityWebRequest.EscapeURL(databaseWorld) + "/player" : databaseUrl.TrimEnd('/') + "/v1/saves/" +
            UnityWebRequest.EscapeURL(databaseWorld) + "/" +
            UnityWebRequest.EscapeURL(databasePlayer) + "/player";

        [Serializable]
        private sealed class DatabaseSnapshot
        {
            public long revision;
            public SaveData payload;
        }

        private IEnumerator LoadDatabase()
        {
            databaseBusy = true;
            using (var request = UnityWebRequest.Get(DatabaseEndpoint))
            {
                request.timeout = 5;
                if(Authenticated)request.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                else request.SetRequestHeader("X-Dev-Token", databaseToken);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var snapshot = JsonUtility.FromJson<DatabaseSnapshot>(request.downloadHandler.text);
                        if (snapshot == null || snapshot.revision < 1) throw new InvalidDataException("Некорректная версия");
                        Restore(snapshot.payload);
                        databaseRevision = snapshot.revision;
                        saveReady = databaseReady = true;
                        EnsureTestSupplies();
                        SaveNow();
                    }
                    catch (Exception e) { Debug.LogWarning("Ошибка загрузки из базы: " + e.Message); }
                }
                else if (request.responseCode == 404)
                {
                    InitializeLocalSave();
                    databaseReady = saveReady;
                }
                else Debug.LogWarning("База недоступна: " + request.error);
            }
            if (!saveReady) InitializeLocalSave();
            databaseBusy = false;
        }

        private IEnumerator PushDatabase()
        {
            databaseBusy = true;
            string body;
            try
            {
                var payload = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                body = JsonUtility.ToJson(new DatabaseSnapshot { revision = databaseRevision, payload = payload });
            }
            catch (Exception e)
            {
                Debug.LogWarning("Ошибка подготовки сохранения: " + e.Message);
                databaseBusy = false;
                yield break;
            }
            using (var request = new UnityWebRequest(DatabaseEndpoint, "PUT"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                if(Authenticated)request.SetRequestHeader("Authorization","Bearer "+IslandSurvival.UI.LocalSession.Token);
                else request.SetRequestHeader("X-Dev-Token", databaseToken);
                request.timeout = 5;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    var result = JsonUtility.FromJson<DatabaseSnapshot>(request.downloadHandler.text);
                    if (result != null && result.revision > databaseRevision) databaseRevision = result.revision;
                    else databaseReady = false;
                }
                else if (request.responseCode == 409)
                {
                    databaseReady = false;
                    Debug.LogError("Конфликт сохранений. Запись в базу остановлена.");
                }
                else Debug.LogWarning("Ошибка записи в базу: " + request.error);
            }
            databaseBusy = false;
        }
    }
}
