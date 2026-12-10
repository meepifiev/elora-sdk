using System;
using System.Collections.Generic;
using Elora.SDK.Editor.Toolkit.Localization;
using Elora.SDK.Simulation;
using UnityEditor;

namespace Elora.SDK.Editor.Simulation
{
    public class SimulationRequestPresenter : IDisposable
    {
        private readonly SimulationSession _session;
        private readonly GameViewHost _host;
        private readonly SimulationDialog _dialog = new SimulationDialog();
        private readonly Queue<Action> _pending = new Queue<Action>();
        private readonly ToolkitLocalization _texts = new ToolkitLocalization();
        private bool _showing;

        public SimulationRequestPresenter(SimulationSession session, GameViewHost host)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _host = host ?? throw new ArgumentNullException(nameof(host));
            SimulationBridge.AdRequested += OnAdRequested;
            SimulationBridge.PurchaseRequested += OnPurchaseRequested;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        public void Dispose()
        {
            SimulationBridge.AdRequested -= OnAdRequested;
            SimulationBridge.PurchaseRequested -= OnPurchaseRequested;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            Reset();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode || change == PlayModeStateChange.EnteredEditMode)
            {
                Reset();
            }
        }

        private void Reset()
        {
            _pending.Clear();
            _showing = false;
            _host.Detach(_dialog);
        }

        private void OnAdRequested(SimulationAdRequest request)
        {
            Enqueue(() => ShowAd(request));
        }

        private void OnPurchaseRequested(SimulationPurchaseRequest request)
        {
            Enqueue(() => ShowPurchase(request));
        }

        private void ShowAd(SimulationAdRequest request)
        {
            if (CanShow() == false)
            {
                request.Complete(request.IsRewarded ? _session.Settings.RewardedResult : _session.Settings.InterstitialResult);
                return;
            }

            if (request.IsRewarded)
            {
                Open("dialog.rewarded", request.RewardId);
                AddButton("dialog.reward", () => request.Complete(AdResult.Rewarded), true);
                AddButton("dialog.closeWithoutReward", () => request.Complete(AdResult.Closed));
            }
            else
            {
                Open("dialog.interstitial", "");
                AddButton("dialog.close", () => request.Complete(AdResult.Shown), true);
            }

            AddFailure("dialog.notShown", () => request.Complete(AdResult.NotShown));
            AddFailure("dialog.failed", () => request.Complete(AdResult.Failed));
        }

        private void ShowPurchase(SimulationPurchaseRequest request)
        {
            if (CanShow() == false)
            {
                request.Complete(_session.Settings.PurchaseResult);
                return;
            }

            string detail = string.IsNullOrEmpty(request.PriceText) ? request.ProductId : request.ProductId + ", " + request.PriceText;
            Open("dialog.purchase", detail);
            AddButton("dialog.purchaseDelivered", () => request.Complete(PurchaseResult.Purchased), true);
            AddButton("dialog.purchaseUndelivered", request.CompleteAsCrashBeforeGrant, false, "dialog.purchaseUndeliveredHint");
            AddButton("dialog.cancel", () => request.Complete(PurchaseResult.Cancelled));
            AddFailure("dialog.purchaseFailed", () => request.Complete(PurchaseResult.Failed));
        }

        private bool CanShow()
        {
            _host.Refresh();
            return _host.HasGameView;
        }

        private void Open(string titleKey, string detail)
        {
            _texts.Language = ToolkitLocalization.StoredLanguage;
            _showing = true;
            _dialog.Present(_texts.Get("dialog.simulation"), _texts.Get(titleKey), detail);
            _host.Attach(_dialog);
        }

        private void AddButton(string textKey, Action complete, bool primary = false, string hintKey = "")
        {
            _dialog.AddButton(_texts.Get(textKey), () => Choose(complete), primary, string.IsNullOrEmpty(hintKey) ? "" : _texts.Get(hintKey));
        }

        private void AddFailure(string textKey, Action complete)
        {
            _dialog.AddFailure(_texts.Get(textKey), () => Choose(complete));
        }

        private void Choose(Action complete)
        {
            _showing = false;
            _host.Detach(_dialog);

            try
            {
                complete();
            }
            finally
            {
                ShowNext();
            }
        }

        private void Enqueue(Action show)
        {
            _pending.Enqueue(show);
            ShowNext();
        }

        private void ShowNext()
        {
            while (_showing == false && _pending.Count > 0)
            {
                _pending.Dequeue()();
            }
        }
    }
}
