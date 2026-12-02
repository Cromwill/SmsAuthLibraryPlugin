using UnityEngine;
using SmsAuthAPI.DTO;
using Newtonsoft.Json;
using System.Collections;
using AdsAppView.Utility;
using SmsAuthAPI.Program;
using UnityEngine.Scripting;
using UnityEngine.Networking;

namespace Agava.Wink
{
    [Preserve]
    public class UpdateService
    {
        private readonly WinkSignInHandlerUI _winkSignInHandlerUI;
        private readonly int _bundlIdVersion;
        private readonly Store _storeName;

        private bool _isEndPrepare = false;

        public bool NeedUpdateApp { get; private set; } = false;
        public string AppLinkInStore { get; private set; }

        public UpdateService(WinkSignInHandlerUI winkSignInHandlerUI, int bundlIdVersion, Store storeName)
        {
            _winkSignInHandlerUI = winkSignInHandlerUI;
            _bundlIdVersion = bundlIdVersion;
            _storeName = storeName;
        }

        public IEnumerator Preparing()
        {
            yield return _winkSignInHandlerUI.Initialize();
            yield return new WaitUntil(() => SmsAuthApi.Initialized);
            yield return null;

            GetUpdateAppInfo();

            yield return new WaitUntil(() => _isEndPrepare);
        }

        private async void GetUpdateAppInfo()
        {
            AppData newData = new() { app_id = Application.identifier, store_id = _storeName.ToString(), platform = "" };
            var updateInfoResponse = await SmsAuthApi.GetUpdatePopupInfo("UpdateApp", "get-update-config", newData);

            if (updateInfoResponse.statusCode == UnityWebRequest.Result.Success)
            {
                if (string.IsNullOrEmpty(updateInfoResponse.body))
                {
                    Debug.LogError($"<color=cyan>Update service:</color> Fail to recieve app link: is Null");
                    NeedUpdateApp = false;
                }
                else
                {
                    UpdateAppInfo appLinks = JsonConvert.DeserializeObject<UpdateAppInfo>(updateInfoResponse.body);

                    Debug.Log($"<color=cyan>Update service:</color> AppId - {appLinks.app_id}, store_id - {appLinks.store_id}\n" +
                        $"update_bundle - {appLinks.update_bundle},  store_link - {appLinks.store_link}");

                    AppLinkInStore = appLinks.store_link;
                    NeedUpdateApp = _bundlIdVersion < appLinks.update_bundle;
                }
            }
            else
            {
                Debug.LogError($"<color=cyan>Update service:</color> Fail to recieve app link: " + updateInfoResponse.statusCode);
                NeedUpdateApp = false;
            }

            _isEndPrepare = true;
        }
    }
}
