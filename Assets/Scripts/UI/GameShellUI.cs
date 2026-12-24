using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankOne
{
    /// <summary>
    /// Root UI and GameState controller managing Title, Tank Selection, Upgrades,
    /// Battle HUD, Pause, Settings, Modals, and End-of-Match flow with 0.3s fade transitions.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private GameObject hangarStageRoot;
        [SerializeField] private GameObject battleStageRoot;
        [SerializeField] private Image hangarTankPreview;

        [Header("Screens")]
        [SerializeField] private GameObject menuShellRoot;
        [SerializeField] private GameObject titleRightPanel;
        [SerializeField] private GameObject levelSelectRightPanel;
        [SerializeField] private GameObject tankSelectRightPanel;
        [SerializeField] private GameObject upgradeRightPanel;
        [SerializeField] private GameObject tankBannerGroup;
        [SerializeField] private GameObject titleLogoObj;
        [SerializeField] private GameObject backToMenuBtnObj;
        [SerializeField] private GameObject battleHudRoot;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private GameObject endedOverlay;
        [SerializeField] private GameObject infoModal;
        [SerializeField] private GameObject settingsModal;
        [SerializeField] private GameObject bonusGemsModal;
        [SerializeField] private Image fadeOverlay;
        [SerializeField] private Image milestoneFlashOverlay;

        [Header("Currency & Banner UI")]
        [SerializeField] private TextMeshProUGUI gemsText;
        [SerializeField] private TextMeshProUGUI coinsText;
        [SerializeField] private TextMeshProUGUI tankNameText;
        [SerializeField] private TextMeshProUGUI tankHpText;
        [SerializeField] private TextMeshProUGUI tankStatsSubText;

        [Header("Level Select")]
        [SerializeField] private TextMeshProUGUI chapterTitleText;
        [SerializeField] private Image[] levelSlotImages;
        [SerializeField] private TextMeshProUGUI[] levelSlotTitles;
        [SerializeField] private TextMeshProUGUI[] levelSlotSubtitles;

        [Header("Tank Select Carousel")]
        [SerializeField] private TextMeshProUGUI chooseHeaderText;
        [SerializeField] private TextMeshProUGUI targetLevelBadgeText;
        [SerializeField] private Image prevTankIcon;
        [SerializeField] private Image centerTankIcon;
        [SerializeField] private Image nextTankIcon;
        [SerializeField] private TextMeshProUGUI playerBadgeText;
        [SerializeField] private GameObject unlockBtnObj;
        [SerializeField] private TextMeshProUGUI unlockCostText;
        [SerializeField] private GameObject unlockedActionGroup;

        [Header("Upgrade Panel")]
        [SerializeField] private Image upgradeTankThumb;
        [SerializeField] private TextMeshProUGUI speedMultText;
        [SerializeField] private TextMeshProUGUI speedCostText;
        [SerializeField] private TextMeshProUGUI powerMultText;
        [SerializeField] private TextMeshProUGUI powerCostText;

        [Header("Battle HUD")]
        [SerializeField] private TextMeshProUGUI p1NameText;
        [SerializeField] private TextMeshProUGUI p2NameText;
        [SerializeField] private Image p1HpFill;
        [SerializeField] private Image p2HpFill;
        [SerializeField] private TextMeshProUGUI p1HpValText;
        [SerializeField] private TextMeshProUGUI p2HpValText;
        [SerializeField] private TextMeshProUGUI turnBannerText;
        [SerializeField] private GameObject bossIntroBannerObj;
        [SerializeField] private TextMeshProUGUI bossIntroBannerText;
        [SerializeField] private Image fuelFill;
        [SerializeField] private Image weaponIconImage;
        [SerializeField] private TextMeshProUGUI weaponAmmoText;
        [SerializeField] private VirtualJoystick moveJoystick;
        [SerializeField] private VirtualJoystick aimJoystick;

        [Header("Modals & Settings")]
        [SerializeField] private TextMeshProUGUI infoMessageText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle shakeToggle;
        [SerializeField] private TextMeshProUGUI endedTitleText;
        [SerializeField] private TextMeshProUGUI endedStatsText;
        [SerializeField] private TextMeshProUGUI endedCoinsText;
        [SerializeField] private TextMeshProUGUI endedGemsText;
        [SerializeField] private TextMeshProUGUI endedPrimaryBtnText;

        [Header("Asset Lookup")]
        [SerializeField] private Sprite[] tankFullSprites;
        [SerializeField] private Sprite[] tankBodySprites;
        [SerializeField] private Sprite[] tankTurretSprites;
        [SerializeField] private Sprite[] weaponIconSprites;

        public GameState CurrentState { get; private set; } = GameState.Title;

        private GameMode _selectedMode = GameMode.VsComputer;
        private int _currentChapter = 1;
        private int _browseIndex;
        private int _selectingPlayerStep = 1; // 1 or 2
        private int _p1TankIndex;
        private int _p2TankIndex = 1;
        private bool _isTransitioning;
        private bool _lastMatchWon;

        private float _displayedP1HpRatio = 1f;
        private float _displayedP2HpRatio = 1f;
        private Coroutine _p1HpTween;
        private Coroutine _p2HpTween;

        public void SetAssetCatalog(
            Sprite[] fullSprites,
            Sprite[] bodySprites,
            Sprite[] turretSprites,
            Sprite[] wepSprites)
        {
            tankFullSprites = fullSprites;
            tankBodySprites = bodySprites;
            tankTurretSprites = turretSprites;
            weaponIconSprites = wepSprites;
        }

        public void BindCampaignReferences(
            GameObject levelPanel,
            TextMeshProUGUI chapTitle,
            Image[] slotImgs,
            TextMeshProUGUI[] slotTitles,
            TextMeshProUGUI[] slotSubs,
            TextMeshProUGUI targetBadge,
            GameObject bossBanner,
            TextMeshProUGUI bossBannerTxt,
            TextMeshProUGUI endPrimaryTxt)
        {
            levelSelectRightPanel = levelPanel;
            chapterTitleText = chapTitle;
            levelSlotImages = slotImgs;
            levelSlotTitles = slotTitles;
            levelSlotSubtitles = slotSubs;
            targetLevelBadgeText = targetBadge;
            bossIntroBannerObj = bossBanner;
            bossIntroBannerText = bossBannerTxt;
            endedPrimaryBtnText = endPrimaryTxt;
        }

        public void BindSceneReferences(
            BattleManager bm, CameraRigController rig,
            GameObject hangarRoot, GameObject battleRoot, Image hangarTankImg,
            GameObject menuRoot, GameObject titlePanel, GameObject selectPanel, GameObject upgPanel,
            GameObject bannerGrp, GameObject logoObj, GameObject backBtn,
            GameObject hudRoot, GameObject pauseObj, GameObject endObj,
            GameObject infoObj, GameObject settingsObj, GameObject gemsObj,
            Image fadeImg, Image flashImg,
            TextMeshProUGUI gemsTxt, TextMeshProUGUI coinsTxt,
            TextMeshProUGUI tNameTxt, TextMeshProUGUI tHpTxt, TextMeshProUGUI tSubTxt,
            TextMeshProUGUI chHeader, Image prevIcon, Image centerIcon, Image nextIcon, TextMeshProUGUI pBadge,
            GameObject unlBtn, TextMeshProUGUI unlCost, GameObject unlActions,
            Image upgThumb, TextMeshProUGUI spdMult, TextMeshProUGUI spdCost, TextMeshProUGUI powMult, TextMeshProUGUI powCost,
            TextMeshProUGUI p1Name, TextMeshProUGUI p2Name, Image p1Fill, Image p2Fill,
            TextMeshProUGUI p1Val, TextMeshProUGUI p2Val, TextMeshProUGUI turnTxt,
            Image fFill, Image wIcon, TextMeshProUGUI wAmmo, VirtualJoystick moveJoy, VirtualJoystick aimJoy,
            TextMeshProUGUI infoMsg, Slider musSlider, Slider sfxSl, Toggle shToggle,
            TextMeshProUGUI endTitle, TextMeshProUGUI endStats, TextMeshProUGUI endCoins, TextMeshProUGUI endGems)
        {
            battleManager = bm;
            cameraRig = rig;
            hangarStageRoot = hangarRoot;
            battleStageRoot = battleRoot;
            hangarTankPreview = hangarTankImg;
            menuShellRoot = menuRoot;
            titleRightPanel = titlePanel;
            tankSelectRightPanel = selectPanel;
            upgradeRightPanel = upgPanel;
            tankBannerGroup = bannerGrp;
            titleLogoObj = logoObj;
            backToMenuBtnObj = backBtn;
            battleHudRoot = hudRoot;
            pauseOverlay = pauseObj;
            endedOverlay = endObj;
            infoModal = infoObj;
            settingsModal = settingsObj;
            bonusGemsModal = gemsObj;
            fadeOverlay = fadeImg;
            milestoneFlashOverlay = flashImg;
            gemsText = gemsTxt;
            coinsText = coinsTxt;
            tankNameText = tNameTxt;
            tankHpText = tHpTxt;
            tankStatsSubText = tSubTxt;
            chooseHeaderText = chHeader;
            prevTankIcon = prevIcon;
            centerTankIcon = centerIcon;
            nextTankIcon = nextIcon;
            playerBadgeText = pBadge;
            unlockBtnObj = unlBtn;
            unlockCostText = unlCost;
            unlockedActionGroup = unlActions;
            upgradeTankThumb = upgThumb;
            speedMultText = spdMult;
            speedCostText = spdCost;
            powerMultText = powMult;
            powerCostText = powCost;
            p1NameText = p1Name;
            p2NameText = p2Name;
            p1HpFill = p1Fill;
            p2HpFill = p2Fill;
            p1HpValText = p1Val;
            p2HpValText = p2Val;
            turnBannerText = turnTxt;
            fuelFill = fFill;
            weaponIconImage = wIcon;
            weaponAmmoText = wAmmo;
            moveJoystick = moveJoy;
            aimJoystick = aimJoy;
            infoMessageText = infoMsg;
            musicSlider = musSlider;
            sfxSlider = sfxSl;
            shakeToggle = shToggle;
            endedTitleText = endTitle;
            endedStatsText = endStats;
            endedCoinsText = endCoins;
            endedGemsText = endGems;
        }

        private void Start()
        {
            if (Application.isMobilePlatform)
                Application.targetFrameRate = 60;

            GameData.EnsureInitialized();

            if (battleManager != null)
            {
                battleManager.OnBattleStateUpdated += RefreshBattleHud;
                battleManager.OnMatchEnded += HandleMatchEnded;
            }

            if (moveJoystick != null)
                moveJoystick.OnValueChanged += v => battleManager?.SetVirtualMoveInput(v.x);
            if (aimJoystick != null)
                aimJoystick.OnValueChanged += v => battleManager?.AimFromJoystick(v);

            if (musicSlider != null)
            {
                musicSlider.value = GameData.MusicVolume;
                musicSlider.onValueChanged.AddListener(v =>
                {
                    GameData.MusicVolume = v;
                    SoundManager.Instance?.RefreshVolumes();
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.value = GameData.SfxVolume;
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    GameData.SfxVolume = v;
                    SoundManager.Instance?.RefreshVolumes();
                });
            }

            if (shakeToggle != null)
            {
                shakeToggle.isOn = GameData.ScreenShakeEnabled;
                shakeToggle.onValueChanged.AddListener(v => GameData.ScreenShakeEnabled = v);
            }

            ApplyStateImmediate(GameState.Title);
            StartCoroutine(HangarTankBreathingLoop());
        }

        private IEnumerator HangarTankBreathingLoop()
        {
            Vector3 baseScale = Vector3.one;
            if (hangarTankPreview != null) baseScale = hangarTankPreview.rectTransform.localScale;
            float t = 0f;
            while (true)
            {
                if (hangarTankPreview != null && hangarStageRoot != null && hangarStageRoot.activeSelf)
                {
                    t += Time.unscaledDeltaTime;
                    float bob = 1f + Mathf.Sin(t * 2.2f) * 0.015f;
                    hangarTankPreview.rectTransform.localScale = new Vector3(baseScale.x, baseScale.y * bob, 1f);
                }
                yield return null;
            }
        }

        // --- Button Handlers ---
        public void OnClickVsComputer()
        {
            SoundManager.Instance?.PlayClick();
            _selectedMode = GameMode.VsComputer;
            _currentChapter = ((GameData.UnlockedLevel - 1) / 5) + 1;
            TransitionToState(GameState.LevelSelect);
        }

        public void OnClickPrevChapter()
        {
            SoundManager.Instance?.PlayClick();
            _currentChapter = Mathf.Max(1, _currentChapter - 1);
            RefreshLevelSelectUI();
        }

        public void OnClickNextChapter()
        {
            SoundManager.Instance?.PlayClick();
            _currentChapter = Mathf.Min(10, _currentChapter + 1);
            RefreshLevelSelectUI();
        }

        public void OnClickLevelSlot(int slotIndex)
        {
            int lvl = (_currentChapter - 1) * 5 + (slotIndex + 1);
            if (lvl > GameData.UnlockedLevel)
            {
                SoundManager.Instance?.PlayClick();
                ShowInfo($"Clear Level {lvl - 1} first to unlock Level {lvl}!");
                return;
            }
            SoundManager.Instance?.PlayClick();
            GameData.SelectedLevel = lvl;
            _selectingPlayerStep = 1;
            _browseIndex = _p1TankIndex;
            TransitionToState(GameState.TankSelect);
        }

        public void OnClickLevel0() => OnClickLevelSlot(0);
        public void OnClickLevel1() => OnClickLevelSlot(1);
        public void OnClickLevel2() => OnClickLevelSlot(2);
        public void OnClickLevel3() => OnClickLevelSlot(3);
        public void OnClickLevel4() => OnClickLevelSlot(4);

        public void OnClickVsFriend()
        {
            SoundManager.Instance?.PlayClick();
            _selectedMode = GameMode.VsFriend;
            _selectingPlayerStep = 1;
            _browseIndex = _p1TankIndex;
            TransitionToState(GameState.TankSelect);
        }

        public void OnClickBackToMenu()
        {
            SoundManager.Instance?.PlayClick();
            if (CurrentState == GameState.Upgrade)
            {
                TransitionToState(GameState.TankSelect);
            }
            else if (CurrentState == GameState.TankSelect)
            {
                if (_selectedMode == GameMode.VsFriend && _selectingPlayerStep == 2)
                {
                    _selectingPlayerStep = 1;
                    _browseIndex = _p1TankIndex;
                    RefreshTankSelectUI();
                }
                else if (_selectedMode == GameMode.VsComputer)
                {
                    TransitionToState(GameState.LevelSelect);
                }
                else
                {
                    TransitionToState(GameState.Title);
                }
            }
            else
            {
                TransitionToState(GameState.Title);
            }
        }

        public void OnClickPrevTank()
        {
            SoundManager.Instance?.PlayClick();
            int count = GameData.Tanks.Count;
            _browseIndex = (_browseIndex - 1 + count) % count;
            RefreshTankSelectUI();
        }

        public void OnClickNextTank()
        {
            SoundManager.Instance?.PlayClick();
            _browseIndex = (_browseIndex + 1) % GameData.Tanks.Count;
            RefreshTankSelectUI();
        }

        public void OnClickUnlockTank()
        {
            var tank = GameData.Tanks[_browseIndex];
            if (GameData.TryUnlockTank(tank))
            {
                SoundManager.Instance?.PlayUpgrade();
                RefreshCurrencyUI();
                RefreshTankSelectUI();
                ShowInfo($"You have unlocked {tank.DisplayName}!");
            }
            else
            {
                SoundManager.Instance?.PlayClick();
                ShowInfo($"You need {tank.UnlockCostCoins} coins to unlock {tank.DisplayName}. Play matches to earn more!");
            }
        }

        public void OnClickChooseTank()
        {
            SoundManager.Instance?.PlayClick();
            var tank = GameData.Tanks[_browseIndex];
            if (!GameData.IsTankUnlocked(tank.Id)) return;

            if (_selectedMode == GameMode.VsFriend && _selectingPlayerStep == 1)
            {
                _p1TankIndex = _browseIndex;
                _selectingPlayerStep = 2;
                // Default P2 browse to a different unlocked tank or first tank
                _browseIndex = (_p1TankIndex + 1) % GameData.Tanks.Count;
                if (!GameData.IsTankUnlocked(GameData.Tanks[_browseIndex].Id)) _browseIndex = _p1TankIndex;
                RefreshTankSelectUI();
                return;
            }

            if (_selectedMode == GameMode.VsFriend && _selectingPlayerStep == 2)
            {
                _p2TankIndex = _browseIndex;
            }
            else
            {
                _p1TankIndex = _browseIndex;
                // Pick AI opponent tank distinct from player if possible
                _p2TankIndex = (_p1TankIndex + Random.Range(1, GameData.Tanks.Count)) % GameData.Tanks.Count;
            }

            StartBattleTransition();
        }

        public void OnClickOpenUpgrade()
        {
            SoundManager.Instance?.PlayClick();
            TransitionToState(GameState.Upgrade);
        }

        public void OnClickUpgradeBack()
        {
            SoundManager.Instance?.PlayClick();
            TransitionToState(GameState.TankSelect);
        }

        public void OnClickUpgradeSpeed()
        {
            var tank = GameData.Tanks[_browseIndex];
            if (GameData.GetSpeedLevel(tank.Id) >= 5)
            {
                ShowInfo("Speed is already at maximum level!");
                return;
            }

            if (GameData.TryUpgradeSpeed(tank.Id))
            {
                SoundManager.Instance?.PlayUpgrade();
                RefreshCurrencyUI();
                RefreshUpgradeUI();
                ShowInfo("You have successfully upgraded speed");
            }
            else
            {
                SoundManager.Instance?.PlayClick();
                ShowInfo($"Not enough coins! Need {GameData.GetSpeedUpgradeCostCoins(tank.Id)} coins.");
            }
        }

        public void OnClickUpgradePower()
        {
            var tank = GameData.Tanks[_browseIndex];
            if (GameData.GetPowerLevel(tank.Id) >= 5)
            {
                ShowInfo("Power is already at maximum level!");
                return;
            }

            if (GameData.TryUpgradePower(tank.Id))
            {
                SoundManager.Instance?.PlayUpgrade();
                RefreshCurrencyUI();
                RefreshUpgradeUI();
                ShowInfo("You have successfully upgraded power");
            }
            else
            {
                SoundManager.Instance?.PlayClick();
                ShowInfo($"Not enough gems! Need {GameData.GetPowerUpgradeCostGems(tank.Id)} gems.");
            }
        }

        public void OnClickFire()
        {
            battleManager?.FireActiveTank();
        }

        public void OnClickSwapWeapon()
        {
            battleManager?.CycleActiveWeapon();
        }

        public void OnClickPause()
        {
            if (CurrentState != GameState.Playing) return;
            SoundManager.Instance?.PlayClick();
            SetPaused(true);
        }

        public void OnClickResume()
        {
            SoundManager.Instance?.PlayClick();
            SetPaused(false);
        }

        public void OnClickRestartMatch()
        {
            SoundManager.Instance?.PlayClick();
            Time.timeScale = 1f;
            SoundManager.Instance?.SetPausedDuck(false);
            StartBattleTransition();
        }

        public void OnClickEndedPrimaryAction()
        {
            SoundManager.Instance?.PlayClick();
            Time.timeScale = 1f;
            SoundManager.Instance?.SetPausedDuck(false);
            if (_selectedMode == GameMode.VsComputer && _lastMatchWon)
            {
                GameData.SelectedLevel = Mathf.Max(1, GameData.SelectedLevel + 1);
            }
            StartBattleTransition();
        }

        public void OnClickExitToMainMenu()
        {
            SoundManager.Instance?.PlayClick();
            Time.timeScale = 1f;
            SoundManager.Instance?.SetPausedDuck(false);
            battleManager?.CleanupMatch();
            TransitionToState(GameState.Title);
        }

        public void OnClickOpenSettings()
        {
            SoundManager.Instance?.PlayClick();
            if (settingsModal != null) settingsModal.SetActive(true);
        }

        public void OnClickCloseSettings()
        {
            SoundManager.Instance?.PlayClick();
            if (settingsModal != null) settingsModal.SetActive(false);
        }

        public void OnClickResetProgress()
        {
            SoundManager.Instance?.PlayClick();
            GameData.ResetAll();
            _browseIndex = 0;
            _p1TankIndex = 0;
            _currentChapter = 1;
            GameData.SelectedLevel = 1;
            if (musicSlider != null) musicSlider.value = GameData.MusicVolume;
            if (sfxSlider != null) sfxSlider.value = GameData.SfxVolume;
            if (shakeToggle != null) shakeToggle.isOn = GameData.ScreenShakeEnabled;
            SoundManager.Instance?.RefreshVolumes();
            RefreshCurrencyUI();
            RefreshLevelSelectUI();
            RefreshTankSelectUI();
            RefreshUpgradeUI();
            if (settingsModal != null) settingsModal.SetActive(false);
            ShowInfo("Progress reset to default!");
        }

        public void OnClickOpenBonusGems()
        {
            SoundManager.Instance?.PlayClick();
            if (bonusGemsModal != null) bonusGemsModal.SetActive(true);
        }

        public void OnClickClaimBonusGems()
        {
            SoundManager.Instance?.PlayUpgrade();
            GameData.Gems += 25;
            GameData.Coins += 50;
            RefreshCurrencyUI();
            if (bonusGemsModal != null) bonusGemsModal.SetActive(false);
            ShowInfo("Supply Drop claimed: +25 Gems & +50 Coins!");
        }

        public void OnClickCloseBonusGems()
        {
            SoundManager.Instance?.PlayClick();
            if (bonusGemsModal != null) bonusGemsModal.SetActive(false);
        }

        public void OnClickCloseInfo()
        {
            SoundManager.Instance?.PlayClick();
            if (infoModal != null) infoModal.SetActive(false);
        }

        public void ShowInfo(string message)
        {
            if (infoMessageText != null) infoMessageText.text = message;
            if (infoModal != null)
            {
                infoModal.SetActive(true);
                StartCoroutine(PopRect(infoModal.GetComponent<RectTransform>()));
            }
        }

        private IEnumerator PopRect(RectTransform rt)
        {
            if (rt == null) yield break;
            yield return Ease.Tween(0.22f, t =>
            {
                rt.localScale = Vector3.one * Mathf.Lerp(0.72f, 1f, t);
            }, Ease.OutBack);
        }

        public void SetPaused(bool paused)
        {
            CurrentState = paused ? GameState.Paused : GameState.Playing;
            Time.timeScale = paused ? 0f : 1f;
            SoundManager.Instance?.SetPausedDuck(paused);
            if (pauseOverlay != null) pauseOverlay.SetActive(paused);
        }

        private void TransitionToState(GameState target)
        {
            if (_isTransitioning) return;
            StartCoroutine(FadeSwitchRoutine(() => ApplyStateImmediate(target)));
        }

        private void StartBattleTransition()
        {
            if (_isTransitioning) return;
            StartCoroutine(FadeSwitchRoutine(() =>
            {
                ApplyStateImmediate(GameState.Playing);
                var p1Def = GameData.Tanks[_p1TankIndex];
                LevelDefinition lvlDef = _selectedMode == GameMode.VsComputer
                    ? GameData.GetLevel(GameData.SelectedLevel)
                    : null;

                int p2Idx = lvlDef != null ? lvlDef.EnemyTankIndex : _p2TankIndex;
                var p2Def = GameData.Tanks[p2Idx];
                _displayedP1HpRatio = 1f;
                _displayedP2HpRatio = 1f;
                if (p1HpFill != null) { p1HpFill.fillAmount = 1f; p1HpFill.color = TankPalette.HealthBarFill; }
                if (p2HpFill != null) { p2HpFill.fillAmount = 1f; p2HpFill.color = TankPalette.HealthBarFill; }

                battleManager.StartMatch(
                    _selectedMode,
                    p1Def, p2Def,
                    tankBodySprites[_p1TankIndex], tankTurretSprites[_p1TankIndex],
                    tankBodySprites[p2Idx], tankTurretSprites[p2Idx],
                    lvlDef
                );
                RefreshBattleHud();
                if (lvlDef != null && lvlDef.IsBoss)
                {
                    StartCoroutine(ShowBossIntroBannerRoutine(lvlDef));
                }
            }));
        }

        private IEnumerator ShowBossIntroBannerRoutine(LevelDefinition lvlDef)
        {
            if (bossIntroBannerObj == null || bossIntroBannerText == null) yield break;
            bossIntroBannerText.text = $"BOSS FIGHT!  LEVEL {lvlDef.LevelNumber}\n{lvlDef.EnemyTitle}  •  {lvlDef.EnemyHp} HP";
            bossIntroBannerObj.SetActive(true);
            var rt = bossIntroBannerObj.GetComponent<RectTransform>();
            SoundManager.Instance?.PlayUpgrade();
            yield return Ease.Tween(0.32f, t =>
            {
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, t);
            }, Ease.OutBack);
            yield return new WaitForSeconds(1.4f);
            yield return Ease.Tween(0.22f, t =>
            {
                if (rt != null) rt.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t);
            }, Ease.OutCubic);
            if (bossIntroBannerObj != null) bossIntroBannerObj.SetActive(false);
        }

        private IEnumerator FadeSwitchRoutine(System.Action onMidpoint)
        {
            _isTransitioning = true;
            if (fadeOverlay != null)
            {
                fadeOverlay.gameObject.SetActive(true);
                yield return Ease.Tween(0.15f, t =>
                {
                    var c = TankPalette.HangarBgDark;
                    c.a = t;
                    fadeOverlay.color = c;
                }, Ease.OutCubic);
            }

            onMidpoint?.Invoke();

            if (fadeOverlay != null)
            {
                yield return Ease.Tween(0.15f, t =>
                {
                    var c = TankPalette.HangarBgDark;
                    c.a = 1f - t;
                    fadeOverlay.color = c;
                }, Ease.OutCubic);
                fadeOverlay.gameObject.SetActive(false);
            }
            _isTransitioning = false;
        }

        private void ApplyStateImmediate(GameState state)
        {
            CurrentState = state;
            Time.timeScale = 1f;

            bool inMenu = state == GameState.Title || state == GameState.LevelSelect || state == GameState.TankSelect || state == GameState.Upgrade;
            if (hangarStageRoot != null) hangarStageRoot.SetActive(inMenu);
            if (battleStageRoot != null) battleStageRoot.SetActive(!inMenu);
            if (menuShellRoot != null) menuShellRoot.SetActive(inMenu);
            if (battleHudRoot != null) battleHudRoot.SetActive(state == GameState.Playing || state == GameState.Paused || state == GameState.Ended);
            if (bossIntroBannerObj != null) bossIntroBannerObj.SetActive(false);
            if (pauseOverlay != null) pauseOverlay.SetActive(state == GameState.Paused);
            if (endedOverlay != null) endedOverlay.SetActive(state == GameState.Ended);
            if (infoModal != null) infoModal.SetActive(false);
            if (settingsModal != null) settingsModal.SetActive(false);
            if (bonusGemsModal != null) bonusGemsModal.SetActive(false);

            if (inMenu)
            {
                cameraRig?.SetHangarMode();
                if (titleRightPanel != null) titleRightPanel.SetActive(state == GameState.Title);
                if (levelSelectRightPanel != null) levelSelectRightPanel.SetActive(state == GameState.LevelSelect);
                if (tankSelectRightPanel != null) tankSelectRightPanel.SetActive(state == GameState.TankSelect);
                if (upgradeRightPanel != null) upgradeRightPanel.SetActive(state == GameState.Upgrade);
                if (titleLogoObj != null) titleLogoObj.SetActive(state == GameState.Title);
                if (tankBannerGroup != null) tankBannerGroup.SetActive(state != GameState.Title);
                if (backToMenuBtnObj != null) backToMenuBtnObj.SetActive(state != GameState.Title);

                RefreshCurrencyUI();
                if (state == GameState.LevelSelect) RefreshLevelSelectUI();
                else RefreshTankSelectUI();
                RefreshUpgradeUI();
            }
        }

        private void RefreshCurrencyUI()
        {
            if (gemsText != null) gemsText.text = GameData.Gems.ToString();
            if (coinsText != null) coinsText.text = GameData.Coins.ToString();
        }

        private void RefreshLevelSelectUI()
        {
            int startLvl = (_currentChapter - 1) * 5 + 1;
            int endLvl = startLvl + 4;
            if (chapterTitleText != null)
                chapterTitleText.text = $"CHAPTER {_currentChapter}  (LV {startLvl}-{endLvl})";

            int unlocked = GameData.UnlockedLevel;
            for (int i = 0; i < 5; i++)
            {
                int lvlNum = startLvl + i;
                var lvlDef = GameData.GetLevel(lvlNum);
                bool isUnlocked = lvlNum <= unlocked;
                bool isCleared = lvlNum < unlocked;

                if (levelSlotImages != null && i < levelSlotImages.Length && levelSlotImages[i] != null)
                {
                    if (!isUnlocked) levelSlotImages[i].color = TankPalette.LockedGray;
                    else if (lvlDef.IsBoss) levelSlotImages[i].color = TankPalette.BossCrimson;
                    else levelSlotImages[i].color = isCleared ? TankPalette.AccentLime : TankPalette.AccentGold;
                }

                if (levelSlotTitles != null && i < levelSlotTitles.Length && levelSlotTitles[i] != null)
                {
                    string prefix = lvlDef.IsBoss ? "BOSS " : "LEVEL ";
                    string suffix = isCleared ? " [CLEAR]" : (!isUnlocked ? " [LOCKED]" : "");
                    levelSlotTitles[i].text = $"{prefix}{lvlNum}{suffix}";
                    levelSlotTitles[i].color = (!isUnlocked || lvlDef.IsBoss) ? TankPalette.TextLight : TankPalette.TextDark;
                }

                if (levelSlotSubtitles != null && i < levelSlotSubtitles.Length && levelSlotSubtitles[i] != null)
                {
                    levelSlotSubtitles[i].text = $"{lvlDef.BiomeName} • {lvlDef.EnemyTitle} • {lvlDef.EnemyHp} HP";
                    levelSlotSubtitles[i].color = (!isUnlocked || lvlDef.IsBoss) ? TankPalette.TextMuted : TankPalette.TextDark;
                }
            }

            // Preview the chapter's Boss on the Hangar floor!
            var bossDef = GameData.GetLevel(endLvl);
            if (hangarTankPreview != null && bossDef.EnemyTankIndex < tankFullSprites.Length)
                hangarTankPreview.sprite = tankFullSprites[bossDef.EnemyTankIndex];
            if (tankNameText != null) tankNameText.text = $"LV.{endLvl} {bossDef.EnemyTitle}";
            if (tankHpText != null) tankHpText.text = $"HP {bossDef.EnemyHp}";
            if (tankStatsSubText != null) tankStatsSubText.text = $"CHAPTER {_currentChapter} BOSS TARGET";
        }

        private void RefreshTankSelectUI()
        {
            int count = GameData.Tanks.Count;
            var cur = GameData.Tanks[_browseIndex];
            int prevIdx = (_browseIndex - 1 + count) % count;
            int nextIdx = (_browseIndex + 1) % count;

            if (hangarTankPreview != null && _browseIndex < tankFullSprites.Length)
                hangarTankPreview.sprite = tankFullSprites[_browseIndex];

            if (tankNameText != null) tankNameText.text = cur.DisplayName;
            if (tankHpText != null) tankHpText.text = $"HP {cur.BaseHp}";
            if (tankStatsSubText != null)
            {
                int spdLvl = GameData.GetSpeedLevel(cur.Id);
                int powLvl = GameData.GetPowerLevel(cur.Id);
                tankStatsSubText.text = $"SPD Lv.{spdLvl}  •  PWR Lv.{powLvl}";
            }

            if (targetLevelBadgeText != null)
            {
                if (_selectedMode == GameMode.VsFriend)
                {
                    targetLevelBadgeText.text = "LOCAL 2P DUEL";
                    targetLevelBadgeText.color = TankPalette.AccentCyan;
                }
                else
                {
                    var lvlDef = GameData.GetLevel(GameData.SelectedLevel);
                    targetLevelBadgeText.text = lvlDef.IsBoss
                        ? $"BOSS FIGHT • LEVEL {lvlDef.LevelNumber}"
                        : $"CAMPAIGN • LEVEL {lvlDef.LevelNumber}";
                    targetLevelBadgeText.color = lvlDef.IsBoss ? TankPalette.BossGold : TankPalette.AccentLime;
                }
            }

            if (chooseHeaderText != null)
                chooseHeaderText.text = _selectingPlayerStep == 1 ? "PLAYER ONE CHOOSE" : "PLAYER TWO CHOOSE";
            if (playerBadgeText != null)
                playerBadgeText.text = _selectingPlayerStep == 1 ? "1P" : "2P";

            if (prevTankIcon != null) prevTankIcon.sprite = tankFullSprites[prevIdx];
            if (centerTankIcon != null) centerTankIcon.sprite = tankFullSprites[_browseIndex];
            if (nextTankIcon != null) nextTankIcon.sprite = tankFullSprites[nextIdx];

            bool unlocked = GameData.IsTankUnlocked(cur.Id);
            if (unlockBtnObj != null) unlockBtnObj.SetActive(!unlocked);
            if (unlockedActionGroup != null) unlockedActionGroup.SetActive(unlocked);
            if (unlockCostText != null) unlockCostText.text = cur.UnlockCostCoins.ToString();
        }

        private void RefreshUpgradeUI()
        {
            var cur = GameData.Tanks[_browseIndex];
            if (upgradeTankThumb != null && _browseIndex < tankFullSprites.Length)
                upgradeTankThumb.sprite = tankFullSprites[_browseIndex];

            int spdLvl = GameData.GetSpeedLevel(cur.Id);
            int powLvl = GameData.GetPowerLevel(cur.Id);

            if (speedMultText != null)
                speedMultText.text = spdLvl >= 5 ? "MAX\nSpeed" : $"x{GameData.GetSpeedMultiplierDisplay(spdLvl)}\nSpeed";
            if (speedCostText != null)
                speedCostText.text = spdLvl >= 5 ? "MAX" : GameData.GetSpeedUpgradeCostCoins(cur.Id).ToString();

            if (powerMultText != null)
                powerMultText.text = powLvl >= 5 ? "MAX\nPower" : $"x{GameData.GetPowerMultiplierDisplay(powLvl)}\nPower";
            if (powerCostText != null)
                powerCostText.text = powLvl >= 5 ? "MAX" : GameData.GetPowerUpgradeCostGems(cur.Id).ToString();
        }

        private void RefreshBattleHud()
        {
            if (battleManager == null || battleManager.Player1 == null || battleManager.Player2 == null) return;

            var p1 = battleManager.Player1;
            var p2 = battleManager.Player2;
            var active = battleManager.ActiveTank;

            if (p1NameText != null) p1NameText.text = $"PLAYER 1 • {p1.Definition.DisplayName}";
            if (p2NameText != null)
            {
                if (battleManager.CurrentMode == GameMode.VsComputer && battleManager.CurrentLevel != null)
                    p2NameText.text = battleManager.CurrentLevel.EnemyTitle;
                else if (battleManager.CurrentMode == GameMode.VsComputer)
                    p2NameText.text = $"COMPUTER • {p2.Definition.DisplayName}";
                else
                    p2NameText.text = $"PLAYER 2 • {p2.Definition.DisplayName}";
            }

            float p1Target = Mathf.Clamp01(p1.CurrentHp / (float)p1.MaxHp);
            float p2Target = Mathf.Clamp01(p2.CurrentHp / (float)p2.MaxHp);

            if (!Mathf.Approximately(p1Target, _displayedP1HpRatio))
            {
                if (_p1HpTween != null) StopCoroutine(_p1HpTween);
                _p1HpTween = StartCoroutine(TweenBarFill(p1HpFill, _displayedP1HpRatio, p1Target, v => _displayedP1HpRatio = v));
            }
            if (!Mathf.Approximately(p2Target, _displayedP2HpRatio))
            {
                if (_p2HpTween != null) StopCoroutine(_p2HpTween);
                _p2HpTween = StartCoroutine(TweenBarFill(p2HpFill, _displayedP2HpRatio, p2Target, v => _displayedP2HpRatio = v));
            }

            if (p1HpValText != null) p1HpValText.text = $"{p1.CurrentHp}/{p1.MaxHp}";
            if (p2HpValText != null) p2HpValText.text = $"{p2.CurrentHp}/{p2.MaxHp}";

            if (turnBannerText != null)
            {
                string lvlTag = battleManager.CurrentMode == GameMode.VsComputer && battleManager.CurrentLevel != null
                    ? (battleManager.CurrentLevel.IsBoss ? $"BOSS LV.{battleManager.CurrentLevel.LevelNumber} • " : $"LV.{battleManager.CurrentLevel.LevelNumber} • ")
                    : "";

                if (battleManager.IsProjectileInFlight) turnBannerText.text = lvlTag + "INCOMING!";
                else if (battleManager.ActiveTurnIndex == 0) turnBannerText.text = lvlTag + "P1 TURN";
                else turnBannerText.text = lvlTag + (battleManager.CurrentMode == GameMode.VsComputer
                    ? (p2.IsBoss ? "BOSS TURN" : "AI TURN")
                    : "P2 TURN");
            }

            if (active != null)
            {
                if (fuelFill != null) fuelFill.fillAmount = Mathf.Clamp01(active.Fuel / 100f);

                int wIdx = active.SelectedWeaponIndex;
                if (weaponIconImage != null && weaponIconSprites != null && wIdx < weaponIconSprites.Length)
                    weaponIconImage.sprite = weaponIconSprites[wIdx];

                if (weaponAmmoText != null)
                {
                    int ammo = active.GetAmmo(wIdx);
                    weaponAmmoText.text = ammo < 0 ? "∞" : $"x{ammo}";
                }
            }
        }

        private static IEnumerator TweenBarFill(Image img, float from, float to, System.Action<float> record)
        {
            if (img == null) yield break;
            yield return Ease.Tween(0.32f, t =>
            {
                float v = Mathf.Lerp(from, to, t);
                img.fillAmount = v;
                img.color = v < 0.30f ? TankPalette.HealthBarLow : TankPalette.HealthBarFill;
                record?.Invoke(v);
            }, Ease.OutCubic, unscaled: false);
        }

        private void HandleMatchEnded(int winnerIndex, int coinsEarned, int gemsEarned)
        {
            StartCoroutine(EndMatchMomentRoutine(winnerIndex, coinsEarned, gemsEarned));
        }

        private IEnumerator EndMatchMomentRoutine(int winnerIndex, int coinsEarned, int gemsEarned)
        {
            CurrentState = GameState.Ended;
            _lastMatchWon = winnerIndex == 0;

            if (winnerIndex == 0) SoundManager.Instance?.PlayVictory();
            else SoundManager.Instance?.PlayDefeat();

            // Milestone flash
            if (milestoneFlashOverlay != null)
            {
                milestoneFlashOverlay.gameObject.SetActive(true);
                yield return Ease.Tween(0.18f, t =>
                {
                    var c = TankPalette.AccentGold;
                    c.a = (1f - t) * 0.55f;
                    milestoneFlashOverlay.color = c;
                }, Ease.OutCubic);
                milestoneFlashOverlay.gameObject.SetActive(false);
            }

            if (endedOverlay != null) endedOverlay.SetActive(true);

            string title;
            if (battleManager.CurrentMode == GameMode.VsComputer && battleManager.CurrentLevel != null)
            {
                if (winnerIndex == 0)
                    title = battleManager.CurrentLevel.IsBoss
                        ? $"BOSS LV.{battleManager.CurrentLevel.LevelNumber} DEFEATED!"
                        : $"LEVEL {battleManager.CurrentLevel.LevelNumber} CLEARED!";
                else
                    title = "DEFEAT!";
            }
            else if (battleManager.CurrentMode == GameMode.VsComputer)
            {
                title = winnerIndex == 0 ? "VICTORY!" : "DEFEAT!";
            }
            else
            {
                title = winnerIndex == 0 ? "PLAYER 1 WINS!" : "PLAYER 2 WINS!";
            }

            if (endedPrimaryBtnText != null)
            {
                endedPrimaryBtnText.text = (_selectedMode == GameMode.VsComputer && _lastMatchWon)
                    ? "NEXT LEVEL"
                    : (_selectedMode == GameMode.VsComputer ? "RETRY" : "PLAY AGAIN");
            }

            if (endedTitleText != null) endedTitleText.text = title;
            if (endedStatsText != null)
            {
                int secs = Mathf.RoundToInt(battleManager.MatchElapsedSeconds);
                endedStatsText.text = $"Match Time: {secs}s  •  Total Coins: {GameData.Coins}  •  Gems: {GameData.Gems}";
            }

            // Pop ended card and animate reward counters
            var card = endedOverlay != null ? endedOverlay.transform.Find("Card")?.GetComponent<RectTransform>() : null;
            if (card != null) StartCoroutine(PopRect(card));

            yield return Ease.Tween(0.45f, t =>
            {
                if (endedCoinsText != null) endedCoinsText.text = $"+{Mathf.RoundToInt(coinsEarned * t)}";
                if (endedGemsText != null) endedGemsText.text = $"+{Mathf.RoundToInt(gemsEarned * t)}";
            }, Ease.OutCubic);
        }
    }
}
