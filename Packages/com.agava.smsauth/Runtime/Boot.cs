using System;
using System.Collections;
using UnityEngine;
using SmsAuthAPI.Program;
using UnityEngine.Scripting;
using AdsAppView.Utility;
using SmsAuthAPI.Utility;
using KinDzaDzaGames.AdvertisementPlugin;
using SheetRemoteConfigs = SmsAuthAPI.Utility.SheetRemoteConfigs;

namespace Agava.Wink
{
    /// <summary>
    ///     Starting auth services and cloud saves.
    /// </summary>
    [DefaultExecutionOrder(-123), Preserve]
    public class Boot : MonoBehaviour, IBoot
    {
        private const float TimeOutTime = 60f;

        [SerializeField] private BuildVersionHolder _buildVersionHolder;
        [SerializeField] private WinkAccessManager _winkAccessManager;
        [SerializeField] private WinkSignInHandlerUI _winkSignInHandlerUI;
        [SerializeField] private SceneLoader _sceneLoader;
        [SerializeField] private LoadingProgressBar _loadingProgressBar;
        [SerializeField] private bool _restartAfterAuth = true;
        [SerializeField] private AdvertisementBoot _advertisementBoot;
        [SerializeField] private AppMetricaInfo _appMetricaInfo;
        [SerializeField] private Links _links;
        [SerializeField] private ABVarioqubSettings _aBVarioqubSettings;

        private Coroutine _signInProcess;
        private PreloadService _preloadService;
        private UpdateService _updateService;
        private bool _bootStarted = false;
        private MetrikaDuplicator _metrikaDuplicator;

        public static Boot Instance { get; private set; }

        public event Action Restarted;

        private void OnDestroy()
        {
            _winkSignInHandlerUI?.Dispose();
            _metrikaDuplicator?.Dispose();
        }

        private void Awake() => _links.Construct();

        private IEnumerator Start()
        {
            Debug.Log("#Boot# : Start plugin initialize");
            Debug.Log("#Boot# name device " + SystemInfo.deviceName);

            DontDestroyOnLoad(this);

            if (_winkSignInHandlerUI == null || _winkAccessManager == null || _buildVersionHolder == null)
                throw new NullReferenceException("#Boot# : Some Auth Component is Missing On Boot!");

            if (Instance == null)
                Instance = this;

            _metrikaDuplicator = new MetrikaDuplicator();
            _metrikaDuplicator.SetPlatformAndVersion(_buildVersionHolder.StoreName.ToString(), _buildVersionHolder.Version);
            _preloadService = new(_winkSignInHandlerUI, _buildVersionHolder.BundleId, _buildVersionHolder.StoreName);
            _updateService = new(_winkSignInHandlerUI, _buildVersionHolder.BundleId, _buildVersionHolder.StoreName);
            _winkAccessManager.Initialize(_metrikaDuplicator);
            _winkAccessManager.AuthorizationSuccessfully += OnSuccessfully;
            _winkSignInHandlerUI.OpenProcessOnWindow();
            yield return new WaitUntil(() => Links.Instance != null);
            yield return _aBVarioqubSettings.Construct(_winkSignInHandlerUI, _appMetricaInfo);
            _winkSignInHandlerUI.Construct(_buildVersionHolder, _aBVarioqubSettings);
            yield return _preloadService.Preparing();

            if (_preloadService.IsPluginAwailable)
            {
                SmsAuthApi.DownloadCloudSavesProgress += OnDownloadCloudSavesProgress;

                yield return _winkAccessManager.Construct();
                _winkSignInHandlerUI.StartService(_winkAccessManager, _advertisementBoot.AdvertisementController.InterstitialPlayer);
                yield return SheetRemoteConfigs.Initialize();

                yield return _updateService.Preparing();
                _winkSignInHandlerUI.SetRemoteTexts();

                if (_updateService.NeedUpdateApp)
                {
                    _winkSignInHandlerUI.OpenUpdateAppWindow(_updateService.AppLinkInStore);
                    yield break;
                }

                yield return _winkAccessManager.TryQuickAccess();
                yield return _advertisementBoot.Construct(vip: WinkAccessManager.Instance.HasAccess || WinkAccessManager.Instance.HasTempAccess, _buildVersionHolder.BundleId, _buildVersionHolder.StoreName.ToString(), Application.identifier, _preloadService.ActualPlatform, Links.Instance.Privacy);

                _winkSignInHandlerUI.DownloadRemoteSettings();

                _signInProcess = StartCoroutine(OnStarted());
                yield return _signInProcess;

                _bootStarted = true;

                var loadingScene = _sceneLoader.LoadGameScene();
                SmsAuthApi.DownloadCloudSavesProgress -= OnDownloadCloudSavesProgress;
                _loadingProgressBar.Enable();
                _winkSignInHandlerUI.CloseProcessOnWindow();

                yield return new WaitUntil(() => { _loadingProgressBar.SetProgress(loadingScene.progress, 0.0f, 1.0f); return loadingScene.isDone; });

                _loadingProgressBar.Disable();
                AnalyticsWinkService.SendStartApp(appId: Application.identifier);
            }
            else
            {
                yield return _advertisementBoot.Construct(vip: false, _buildVersionHolder.BundleId, _buildVersionHolder.StoreName.ToString(), Application.identifier, _preloadService.ActualPlatform, Links.Instance.Privacy);

                if (_advertisementBoot.IsPluginAvailable)
                {
                    if (_advertisementBoot.AdvertisementController.WaitConcernPolicy && _advertisementBoot.AdvertisementController.PolicyAccepted == false)
                        yield return new WaitUntil(() => _advertisementBoot.AdvertisementController.AgreementClosed);

                    AdvertisementController.Instance?.StartInterstitialTimer();
                }

                _winkSignInHandlerUI.TrySetCorrectOrientation();
                _loadingProgressBar.Disable();
                _sceneLoader.LoadGameScene();
            }
        }

        private void OnDownloadCloudSavesProgress(float progress)
            => _loadingProgressBar.SetProgress(progress, 0.0f, 0.5f);

        private IEnumerator OnStarted()
        {
            yield return new WaitWhile(() => SmsAuthApi.Initialized == false);

            if (WinkAccessManager.Instance.HasAccess == false && WinkAccessManager.Instance.HasTempAccess == false && WinkAccessManager.Instance.Authenficated == false)
                _winkSignInHandlerUI.OpenStartWindow();

            yield return new WaitUntil(() => (WinkAccessManager.Instance.HasAccess == true || WinkAccessManager.Instance.HasTempAccess == true || _winkSignInHandlerUI.IsAnyWindowEnabled == false));

            if (UnityEngine.PlayerPrefs.HasKey(SmsAuthAPI.DTO.TokenLifeHelper.Tokens))
            {
                yield return new WaitUntil(() => WinkAccessManager.Instance.Authenficated == true);

                if (WinkAccessManager.Instance.HasAccess || WinkAccessManager.Instance.HasTempAccess)
                    yield return CloudSavesLoading();
            }

#if UNITY_EDITOR || TEST
            Debug.Log($"Boot: App Started. Authenficated: {WinkAccessManager.Instance.Authenficated}");
            Debug.Log($"Boot: App Started. Authorized: {WinkAccessManager.Instance.HasAccess}");
#endif

            yield return new WaitUntil(() => _winkSignInHandlerUI.IsAnyWindowEnabled == false);

            if (AdsAppView.Program.Boot.Instance != null)
            {
                _winkSignInHandlerUI.OpenLoadingPopupWindow();
                AnalyticsWinkService.SendLoadingStart();

                yield return AdsAppView.Program.Boot.Instance.Construct(WinkAccessManager.Instance.HasAccess || WinkAccessManager.Instance.HasTempAccess, Links.Instance.Support);

                AnalyticsWinkService.SendLoadingFinish();
                _winkSignInHandlerUI.CloseLoadingPopupWindow();
            }

            _signInProcess = null;

            if(WinkAccessManager.Instance.HasAccess == false && WinkAccessManager.Instance.HasTempAccess == false && _advertisementBoot.IsPluginAvailable)
                AdvertisementController.Instance?.StartInterstitialTimer();
        }

        private void OnSuccessfully()
        {
            if (_bootStarted == false)
                return;

#if UNITY_EDITOR || TEST
            Debug.Log($"Boot: Access Successfully");
#endif
            StartCoroutine(Loading());
            IEnumerator Loading()
            {
                yield return CloudSavesLoading();
                Restarted?.Invoke();

                if (_restartAfterAuth)
                    _sceneLoader.LoadGameScene();
            }
        }

        private IEnumerator CloudSavesLoading()
        {
#if UNITY_EDITOR || TEST
            Debug.Log($"Boot: Try load cloud saves");
#endif

            Coroutine cancelation = null;
            cancelation = StartCoroutine(TimeOutWaiting());

            var task = SmsAuthAPI.Utility.PlayerPrefs.Load();
            yield return new WaitUntil(() => task.IsCompleted);

            if (cancelation != null)
                StopCoroutine(cancelation);
        }

        private IEnumerator TimeOutWaiting()
        {
            yield return new WaitForSecondsRealtime(TimeOutTime);

            StopCoroutine(_signInProcess);
            _winkSignInHandlerUI.CloseAllWindows();
            _winkSignInHandlerUI.OpenWindow(WindowType.Fail);

#if UNITY_EDITOR || TEST
            Debug.Log($"Boot: Time Out!");
#endif
        }
    }
}
