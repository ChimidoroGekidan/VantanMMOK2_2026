using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FusionCasualMMO
{
    /// <summary>
    /// Runtime skill-tree panel. It is attached by UIGameplay so no scene wiring is required.
    /// </summary>
    public sealed class UISkillTree : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private static readonly SkillNodeId[] RootNodeIds = { SkillNodeId.Burning, SkillNodeId.Freezing, SkillNodeId.Lifesteal };
        private static readonly SkillNodeId[] BranchNodeIds =
        {
            SkillNodeId.BurnDuration, SkillNodeId.BurnDamage,
            SkillNodeId.FreezeDuration, SkillNodeId.ShatterDamage,
            SkillNodeId.LifestealPower, SkillNodeId.Bloodlust,
        };
        private static readonly string[] RootNames = { "火の心得", "氷の心得", "吸血の心得" };
        private static readonly string[] RootDescriptions =
        {
            "攻撃に火を宿し、敵を3秒間燃やす",
            "攻撃で敵を0.4秒間凍らせる",
            "敵に与えたダメージの10%を体力に吸収",
        };
        private static readonly string[] BranchNames = { "燃焼延長", "やけど威力", "凍結延長", "砕氷", "吸血率", "血の渇き" };
        private static readonly float[] BranchUnits = { 1f, 1f, 1f, 1f, 1f, 1f };
        private static readonly string[] BranchUnitsSuffix = { "秒", "% / 秒", "秒", "%", "%", "%" };
        private static readonly float[] BranchCenters = { -485f, -295f, -95f, 95f, 295f, 485f };
        private static readonly float[] RootCenters = { -390f, 0f, 390f };
        private static readonly Color[] BranchColors =
        {
            new Color(0.96f, 0.43f, 0.2f),
            new Color(0.31f, 0.72f, 0.95f),
            new Color(0.56f, 0.82f, 0.48f),
        };

        private readonly Button[] _rootButtons = new Button[RootNodeIds.Length];
        private readonly TextMeshProUGUI[] _rootRankLabels = new TextMeshProUGUI[RootNodeIds.Length];
        private readonly TextMeshProUGUI[] _rootButtonLabels = new TextMeshProUGUI[RootNodeIds.Length];
        private readonly List<GameObject> _dynamicTreeObjects = new();

        private GameManager _gameManager;
        private Player _player;
        private TMP_FontAsset _font;
        private GameObject _panel;
        private RectTransform _treeContent;
        private ScrollRect _treeScrollRect;
        private Button _toggleButton;
        private TextMeshProUGUI _pointsLabel;
        private int _lastSkillPoints = int.MinValue;
        private int _lastSkillTreeRevision = int.MinValue;
        private int _lastVisibleStageCount = 1;
        private CursorLockMode _previousCursorLockState;
        private bool _previousCursorVisible;
        private bool _isOpen;

        public void Initialize(GameManager gameManager, TMP_FontAsset font)
        {
            _gameManager = gameManager;
            _font = font;
        }

        private void Start()
        {
            if (ApplicationSettings.IsBatchMode)
            {
                enabled = false;
                return;
            }

            BuildInterface();
        }

        private void Update()
        {
            if (_panel == null)
                return;

            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            {
                SetOpen(!_isOpen);
            }

            if (_gameManager == null)
                _gameManager = FindFirstObjectByType<GameManager>();

            Player localPlayer = _gameManager != null ? _gameManager.LocalPlayer : null;
            bool playerReady = localPlayer != null && localPlayer.HasPlayerData;
            _toggleButton.interactable = playerReady;

            if (playerReady == false)
            {
                if (_isOpen)
                    SetOpen(false);
                _player = null;
                return;
            }

            bool playerChanged = localPlayer != _player;
            _player = localPlayer;

            if (playerChanged)
            {
                _lastVisibleStageCount = 1;
                if (_treeScrollRect != null)
                    _treeScrollRect.verticalNormalizedPosition = 1f;
            }

            if (playerChanged || _lastSkillPoints != _player.SkillPoints || _lastSkillTreeRevision != _player.SkillTreeRevision)
                RefreshTree();
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject("Skill Tree Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _toggleButton = CreateButton(canvasObject.transform, "スキル [K]", new Vector2(1f, 1f), new Vector2(-96f, -32f), new Vector2(164f, 48f), new Color(0.12f, 0.2f, 0.27f, 0.96f), 18);
            _toggleButton.onClick.AddListener(() => SetOpen(!_isOpen));

            _panel = CreatePanel(canvasObject.transform, "スキルツリー", new Vector2(1220f, 760f), new Color(0.035f, 0.055f, 0.075f, 0.97f));
            var panelRect = _panel.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-20f, -20f);
            _panel.SetActive(false);

            CreateText(_panel.transform, "Title", "スキルツリー", new Vector2(-220f, 326f), new Vector2(330f, 48f), 32, TextAlignmentOptions.Left, Color.white);
            _pointsLabel = CreateText(_panel.transform, "Points", "スキルポイント: 0", new Vector2(190f, 326f), new Vector2(300f, 44f), 21, TextAlignmentOptions.Right, new Color(0.78f, 0.91f, 1f));
            CreateText(_panel.transform, "Growth Note", "左右どちらの枝も育成可能。段階を終えると下のノードが解放（ホイールでスクロール）", new Vector2(0f, -347f), new Vector2(1050f, 30f), 15, TextAlignmentOptions.Center, new Color(0.74f, 0.8f, 0.84f));

            var closeButton = CreateButton(_panel.transform, "閉じる", new Vector2(1f, 1f), new Vector2(-55f, -33f), new Vector2(82f, 34f), new Color(0.24f, 0.29f, 0.34f), 15);
            closeButton.onClick.AddListener(() => SetOpen(false));

            CreateTreeScrollView();
            for (int root = 0; root < RootNodeIds.Length; root++)
                CreateRootNode(root);
        }

        private void CreateTreeScrollView()
        {
            var viewportObject = new GameObject("Tree Viewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            viewportObject.transform.SetParent(_panel.transform, false);
            var viewportRect = viewportObject.GetComponent<RectTransform>();
            viewportRect.anchorMin = viewportRect.anchorMax = new Vector2(0.5f, 0.5f);
            viewportRect.pivot = new Vector2(0.5f, 0.5f);
            viewportRect.sizeDelta = new Vector2(1160f, 570f);
            viewportRect.anchoredPosition = new Vector2(0f, -18f);

            var viewportImage = viewportObject.GetComponent<Image>();
            viewportImage.color = Color.white;
            viewportImage.raycastTarget = true;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            var contentObject = new GameObject("Tree Content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            _treeContent = contentObject.GetComponent<RectTransform>();
            _treeContent.anchorMin = new Vector2(0f, 1f);
            _treeContent.anchorMax = new Vector2(1f, 1f);
            _treeContent.pivot = new Vector2(0.5f, 1f);
            _treeContent.sizeDelta = new Vector2(0f, 570f);

            _treeScrollRect = viewportObject.GetComponent<ScrollRect>();
            _treeScrollRect.content = _treeContent;
            _treeScrollRect.viewport = viewportRect;
            _treeScrollRect.horizontal = false;
            _treeScrollRect.vertical = true;
            _treeScrollRect.movementType = ScrollRect.MovementType.Clamped;
            _treeScrollRect.scrollSensitivity = 32f;
        }

        private void CreateRootNode(int rootIndex)
        {
            float centerX = RootCenters[rootIndex];
            var card = CreateTreeCard($"Root {rootIndex}", centerX, 56f, new Vector2(260f, 108f), BranchColors[rootIndex]);
            CreateText(card.transform, "Name", RootNames[rootIndex], new Vector2(0f, 32f), new Vector2(238f, 28f), 18, TextAlignmentOptions.Center, BranchColors[rootIndex]);
            CreateText(card.transform, "Description", RootDescriptions[rootIndex], new Vector2(0f, 4f), new Vector2(238f, 28f), 12, TextAlignmentOptions.Center, new Color(0.8f, 0.85f, 0.89f));
            _rootRankLabels[rootIndex] = CreateText(card.transform, "Rank", "未開放", new Vector2(-70f, -39f), new Vector2(100f, 20f), 12, TextAlignmentOptions.Left, new Color(0.88f, 0.92f, 0.94f));

            int capturedIndex = rootIndex;
            _rootButtons[rootIndex] = CreateButton(card.transform, "能力開放", new Vector2(1f, 0f), new Vector2(-10f, 4f), new Vector2(120f, 28f), new Color(0.12f, 0.39f, 0.46f), 12);
            _rootButtonLabels[rootIndex] = _rootButtons[rootIndex].GetComponentInChildren<TextMeshProUGUI>(true);
            _rootButtons[rootIndex].onClick.AddListener(() =>
            {
                if (_player != null)
                    _player.RequestSkillUpgrade(RootNodeIds[capturedIndex]);
            });
        }

        private void RefreshTree()
        {
            _lastSkillPoints = _player.SkillPoints;
            _lastSkillTreeRevision = _player.SkillTreeRevision;
            _pointsLabel.text = $"スキルポイント: {_player.SkillPoints}";

            int maximumVisibleStage = 1;
            for (int branch = 0; branch < BranchNodeIds.Length; branch++)
            {
                int totalRanks = _player.GetSkillRank(BranchNodeIds[branch]);
                maximumVisibleStage = Mathf.Max(maximumVisibleStage, SkillTreeRules.GetStageNumber(totalRanks) + 1);
            }

            float contentHeight = Mathf.Max(570f, 266f + (maximumVisibleStage - 1) * 142f);
            _treeContent.sizeDelta = new Vector2(0f, contentHeight);

            for (int root = 0; root < RootNodeIds.Length; root++)
            {
                int rank = _player.GetSkillRank(RootNodeIds[root]);
                _rootRankLabels[root].text = rank > 0 ? "開放済み" : "未開放";
                _rootButtons[root].interactable = rank == 0 && _player.SkillPoints >= SkillTreeRules.PointsPerRank;
                _rootButtonLabels[root].text = rank > 0 ? "開放済み" : _player.SkillPoints > 0 ? "能力開放 (1 pt)" : "ポイント不足";
            }

            foreach (var treeObject in _dynamicTreeObjects)
                Destroy(treeObject);
            _dynamicTreeObjects.Clear();

            CreateTreeConnections();
            for (int branch = 0; branch < BranchNodeIds.Length; branch++)
                CreateBranchNodes(branch);

            if (maximumVisibleStage > _lastVisibleStageCount)
                _treeScrollRect.verticalNormalizedPosition = 0f;
            _lastVisibleStageCount = maximumVisibleStage;
        }

        private void CreateTreeConnections()
        {
            for (int root = 0; root < RootNodeIds.Length; root++)
            {
                float rootX = RootCenters[root];
                float junctionY = 128f;
                Color rootColor = _player.GetSkillRank(RootNodeIds[root]) > 0
                    ? BranchColors[root]
                    : new Color(0.38f, 0.43f, 0.48f);
                CreateTreeConnection(rootX, 110f, rootX, junctionY, rootColor);

                for (int side = 0; side < 2; side++)
                {
                    int branch = root * 2 + side;
                    float branchX = BranchCenters[branch];
                    CreateTreeConnection(rootX, junctionY, branchX, junctionY, rootColor);
                    CreateTreeConnection(branchX, junctionY, branchX, 134f, rootColor);

                    int visibleStages = Mathf.Max(1, SkillTreeRules.GetStageNumber(_player.GetSkillRank(BranchNodeIds[branch])) + 1);
                    for (int stage = 1; stage < visibleStages; stage++)
                    {
                        float previousBottom = 190f + (stage - 1) * 142f + 56f;
                        float nextTop = 190f + stage * 142f - 56f;
                        CreateTreeConnection(branchX, previousBottom, branchX, nextTop, BranchColors[root]);
                    }
                }
            }
        }

        private void CreateBranchNodes(int branch)
        {
            SkillNodeId nodeId = BranchNodeIds[branch];
            int totalRanks = _player.GetSkillRank(nodeId);
            int currentStage = SkillTreeRules.GetStageNumber(totalRanks);
            int currentStageRank = SkillTreeRules.GetCurrentStageRank(totalRanks);
            bool rootUnlocked = _player.GetSkillRank(RootNodeIds[branch / 2]) > 0;
            Color branchColor = BranchColors[branch / 2];

            for (int stage = 1; stage <= currentStage + 1; stage++)
            {
                int rank = stage < currentStage ? SkillTreeRules.GetStageRankCap(stage) : stage == currentStage ? currentStageRank : 0;
                int rankCap = SkillTreeRules.GetStageRankCap(stage);
                float centerY = 190f + (stage - 1) * 142f;
                var card = CreateTreeCard($"{BranchNames[branch]} Stage {stage}", BranchCenters[branch], centerY, new Vector2(172f, 112f), branchColor);
                CreateText(card.transform, "Name", $"{BranchNames[branch]} {stage}", new Vector2(0f, 37f), new Vector2(160f, 22f), 12, TextAlignmentOptions.Center, branchColor);
                CreateText(card.transform, "Bonus", GetStageBonusText(branch, stage, rankCap), new Vector2(0f, 15f), new Vector2(160f, 22f), 11, TextAlignmentOptions.Center, new Color(0.84f, 0.89f, 0.92f));
                CreateText(card.transform, "Rank", $"ランク {rank}/{rankCap}", new Vector2(0f, -8f), new Vector2(150f, 18f), 11, TextAlignmentOptions.Center, Color.white);

                var upgradeButton = CreateButton(card.transform, "強化", new Vector2(0.5f, 0f), new Vector2(0f, 3f), new Vector2(128f, 24f), new Color(0.12f, 0.39f, 0.46f), 11);
                var label = upgradeButton.GetComponentInChildren<TextMeshProUGUI>(true);
                bool currentNode = stage == currentStage;
                upgradeButton.interactable = currentNode && rootUnlocked && _player.SkillPoints >= SkillTreeRules.PointsPerRank;

                if (rootUnlocked == false)
                    label.text = "能力開放が必要";
                else if (stage > currentStage)
                    label.text = "前の段階を強化";
                else if (currentNode && _player.SkillPoints < SkillTreeRules.PointsPerRank)
                    label.text = "ポイント不足";
                else if (currentNode)
                    label.text = "強化 (+1 pt)";
                else
                    label.text = "完了";

                int capturedBranch = branch;
                upgradeButton.onClick.AddListener(() =>
                {
                    if (_player != null)
                        _player.RequestSkillUpgrade(BranchNodeIds[capturedBranch]);
                });

                _dynamicTreeObjects.Add(card);
            }
        }

        private static string GetStageBonusText(int branch, int stage, int rankCap)
        {
            float value = BranchUnits[branch] * stage;
            string valueText = Mathf.Approximately(value, Mathf.Round(value))
                ? Mathf.RoundToInt(value).ToString()
                : value.ToString("0.#");
            return $"+{valueText}{BranchUnitsSuffix[branch]} × {rankCap}";
        }

        private GameObject CreateTreeCard(string name, float centerX, float centerY, Vector2 size, Color branchColor)
        {
            var card = CreatePanel(_treeContent, name, size, new Color(0.08f, 0.12f, 0.16f, 1f));
            var rect = card.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(centerX, -centerY);
            card.GetComponent<Image>().color = new Color(0.08f + branchColor.r * 0.03f, 0.12f + branchColor.g * 0.03f, 0.16f + branchColor.b * 0.03f, 1f);
            return card;
        }

        private void CreateTreeConnection(float startX, float startY, float endX, float endY, Color color)
        {
            var line = new GameObject("Skill Connection", typeof(RectTransform), typeof(Image));
            line.transform.SetParent(_treeContent, false);
            var rect = line.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2((startX + endX) * 0.5f, -(startY + endY) * 0.5f);
            Vector2 direction = new Vector2(endX - startX, startY - endY);
            rect.sizeDelta = new Vector2(direction.magnitude, 5f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var image = line.GetComponent<Image>();
            image.color = new Color(color.r, color.g, color.b, 0.75f);
            image.raycastTarget = false;
            _dynamicTreeObjects.Add(line);
        }

        private void SetOpen(bool open)
        {
            if (_isOpen == open)
                return;

            if (open)
            {
                _previousCursorLockState = Cursor.lockState;
                _previousCursorVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = _previousCursorLockState;
                Cursor.visible = _previousCursorVisible;
            }

            _isOpen = open;
            IsOpen = open;
            if (_panel != null)
                _panel.SetActive(open);
        }

        private void OnDestroy()
        {
            if (_isOpen)
            {
                IsOpen = false;
                Cursor.lockState = _previousCursorLockState;
                Cursor.visible = _previousCursorVisible;
            }
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, Color color, int fontSize)
        {
            var buttonObject = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            buttonObject.GetComponent<Image>().color = color;

            var text = CreateText(buttonObject.transform, "Label", label, Vector2.zero, size - new Vector2(12f, 4f), fontSize, TextAlignmentOptions.Center, Color.white);
            Stretch(text.rectTransform);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            return button;
        }

        private TextMeshProUGUI CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            var text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = _font != null ? _font : TMP_Settings.defaultFontAsset;
            if (text.font == null)
                text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static void PlaceAt(RectTransform rect, Vector2 position)
        {
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 2f);
            rect.offsetMax = new Vector2(-6f, -2f);
        }
    }
}
