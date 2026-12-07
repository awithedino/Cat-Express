using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CatExpress.Game
{
    /// <summary>Presents the three attempt outcomes over the live board.</summary>
    [DisallowMultipleComponent]
    public sealed class MochiOutcomePanel : MonoBehaviour
    {
        [SerializeField, Tooltip("Optional 3D stage for Mochi's fallback. Empty while the avatar uses the 2D poses.")]
        private MochiStage stage;
        [SerializeField, Tooltip("Blocks board and HUD clicks even when its tint is clear.")]
        private Image backdrop;
        [SerializeField, Tooltip("The bordered live Mochi portrait.")]
        private MochiAvatarView avatar;
        [SerializeField, Tooltip("Content hidden while the player holds to see the board.")]
        private CanvasGroup content;
        [SerializeField, Tooltip("Outcome heading.")]
        private TMP_Text title;
        [SerializeField, Tooltip("Extra slots explanation shown on the revive screen.")]
        private TMP_Text explanation;
        [SerializeField, Tooltip("Next level, restart or refill button.")]
        private Button action;
        [SerializeField, Tooltip("Label on the next level, restart or refill button.")]
        private TMP_Text actionLabel;
        [SerializeField, Tooltip("Gold win button sprite.")]
        private Sprite winButton;
        [SerializeField, Tooltip("Blue restart button sprite.")]
        private Sprite loseButton;
        [SerializeField, Tooltip("Simulated rewarded revive button.")]
        private Button revive;
        [SerializeField, Tooltip("Ends the attempt and opens the losing screen.")]
        private Button giveUp;
        [SerializeField, Tooltip("Hold to see the stuck loop.")]
        private OutcomeBoardPeek peek;
        [SerializeField, Tooltip("The hold or release instruction.")]
        private TMP_Text peekLabel;
        [SerializeField, Tooltip("Confetti that falls from the top of the screen on the win screen.")]
        private OutcomeConfetti confetti;

        private Color dim;
        private bool reviving;

        public bool IsOpen => gameObject.activeSelf;
        public event Action Accepted;
        public event Action ReviveRequested;
        public event Action GiveUpRequested;

        private void Awake()
        {
            dim = backdrop.color;
            avatar.Bind(stage);
        }

        private void OnEnable()
        {
            action.onClick.AddListener(Accept);
            revive.onClick.AddListener(RequestRevive);
            giveUp.onClick.AddListener(RequestGiveUp);
        }

        private void OnDisable()
        {
            action.onClick.RemoveListener(Accept);
            revive.onClick.RemoveListener(RequestRevive);
            giveUp.onClick.RemoveListener(RequestGiveUp);
            reviving = false;
        }

        public void ShowWin(string label)
        {
            Show("Awesome", MochiAction.WinPaperPopper, false);
            actionLabel.text = label;
            action.image.sprite = winButton;
        }

        public void ShowLoss(bool needsLives)
        {
            Show("Out of Moves", MochiAction.LoseSitAndCry, false);
            actionLabel.text = needsLives ? "Refill lives" : "Restart";
            action.image.sprite = loseButton;
        }

        public void ShowRevive(int extraSlots = 3)
        {
            Show("No Available Moves!", MochiAction.ReviveCoverMouth, true);
            explanation.text = $"Adding {extraSlots} slots might help you out!";
        }

        public void Hide() => gameObject.SetActive(false);

        private void Show(string heading, MochiAction pose, bool offerRevive)
        {
            gameObject.SetActive(true);
            reviving = offerRevive;
            SetBoardPeek(false);
            title.text = heading;
            action.gameObject.SetActive(!offerRevive);
            explanation.gameObject.SetActive(offerRevive);
            revive.gameObject.SetActive(offerRevive);
            giveUp.gameObject.SetActive(offerRevive);
            peek.gameObject.SetActive(offerRevive);
            if (confetti != null)
                confetti.gameObject.SetActive(pose == MochiAction.WinPaperPopper);
            avatar.Show(pose);
        }

        internal void SetBoardPeek(bool held)
        {
            var showingBoard = held && reviving;
            var tint = dim;
            if (showingBoard)
                tint.a = 0f;
            backdrop.color = tint;
            content.alpha = showingBoard ? 0f : 1f;
            content.blocksRaycasts = !showingBoard;
            peekLabel.text = showingBoard ? "Release to return" : "Hold to see board";
        }

        private void Accept() => Accepted?.Invoke();
        private void RequestRevive() => ReviveRequested?.Invoke();
        private void RequestGiveUp() => GiveUpRequested?.Invoke();
    }
}
