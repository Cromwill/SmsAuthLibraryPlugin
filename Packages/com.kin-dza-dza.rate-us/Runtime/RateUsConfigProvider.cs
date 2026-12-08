using System;
using System.Text;
using UnityEngine;
using Newtonsoft.Json;
using UnityEngine.Scripting;
using System.Threading.Tasks;
using UnityEngine.Networking;

namespace KinDzaDza.RateUs
{
    [Preserve]
    public class RateUsConfigProvider
    {
        private readonly Store _store;
        private RateUsConfig _config;
        private string _serverPath;

        public RateUsConfigProvider(Store store, string serverPath)
        {
            _store = store;
            _serverPath = serverPath;
        }

        public async Task<RateUsConfig> GetConfig()
        {
            if (_config != null)
            {
                return _config;
            }

            Debug.Log($"[{nameof(RateUsConfigProvider)}] app_id: {Application.identifier.ToLower()}, store_id: {_store}");

            string json = JsonConvert.SerializeObject(new {app_id = Application.identifier, store_id = _store.ToString(), platform = "" });
            string url = $"https://{_serverPath}/api/{Constants.ControllerName}/{Constants.RateUsConfigName}";

            using (UnityWebRequest webRequest = CreateWebRequest(url, UnityWebRequest.kHttpVerbPOST, uploadBody: json))
            {
                webRequest.SendWebRequest();

                await WaitProccessing(webRequest);
                TryShowRequestInfo(webRequest, $"{Constants.ControllerName}/{Application.identifier.ToLower()}/{_store}");

                if (webRequest.result != UnityWebRequest.Result.Success || string.IsNullOrEmpty(webRequest.downloadHandler.text))
                {
                    Debug.LogError($"[{nameof(RateUsConfigProvider)}]: Fail to receive {Constants.RateUsConfigName}: {webRequest.responseCode} {webRequest.error} {webRequest.downloadHandler.text}");
                    return null;
                }

                _config = JsonConvert.DeserializeObject<RateUsConfig>(webRequest.downloadHandler.text);

                return _config;
            }
        }

        public async Task<Response> GetRemoteServerConfig()
        {
            string url = $"https://{_serverPath}/api/remoteconfig/getremote-table/";

            using (UnityWebRequest webRequest = CreateWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                webRequest.SendWebRequest();

                await WaitProccessing(webRequest);
                TryShowRequestInfo(webRequest, "remoteconfig/getremote-table");

                var body = webRequest.downloadHandler.text;
                return new Response(webRequest.result, webRequest.result.ToString(), body, false);
            }
        }

        private async Task WaitProccessing(UnityWebRequest webRequest, Action<float> progress = null)
        {
            while (webRequest.result == UnityWebRequest.Result.InProgress)
            {
                progress?.Invoke(webRequest.downloadProgress);
                await Task.Yield();
            }
        }

        private void TryShowRequestInfo(UnityWebRequest webRequest, string method)
        {
#if UNITY_EDITOR || TEST
            Debug.Log($"response {method} done {webRequest.result}. Result: {webRequest.downloadHandler.text}");
#endif
            if (webRequest.result != UnityWebRequest.Result.Success)
                Debug.Log($"Response {method} fail: {webRequest.error}, {webRequest.result}");
        }

        private UnityWebRequest CreateWebRequest(string path, string requestType, string accessToken = null, string uploadBody = null, bool timeOut = true)
        {
            var webRequest = new UnityWebRequest(path, requestType);
            webRequest.downloadHandler = new DownloadHandlerBuffer();

            if (timeOut)
                webRequest.timeout = Constants.TimeOut;

            if (string.IsNullOrEmpty(uploadBody) == false)
                webRequest.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(uploadBody));

            webRequest.SetRequestHeader(Constants.ContentType, Constants.AppJson);

            if (string.IsNullOrEmpty(accessToken) == false)
                webRequest.SetRequestHeader("Authorization", $"Bearer {accessToken}");

            return webRequest;
        }
    }
}
