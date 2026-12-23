using System;
using System.Collections.Generic;
using Higurashi.IOS.Input;
using UnityEngine;

namespace Higurashi.IOS.Runtime.Input
{
    public sealed class TouchInputBehaviour : MonoBehaviour
    {
        private readonly TouchInputRouter _router = new TouchInputRouter();
        private readonly List<PointerSample> _rawSamples = new List<PointerSample>(5);
#if UNITY_EDITOR || UNITY_STANDALONE
        private bool _mouseIsDown;
#endif

        public event Action<NovelInputAction> ActionRaised;

        public bool FastTraversalActive { get; set; }
        public bool CanInterceptUiForFastStop { get; set; }
        public Func<Vector2, bool> UiHitTest { get; set; }

        public bool FastStopArmed => _router.FastStopArmed;
        public bool SuppressUiForFastStop => _router.SuppressUiForFastStop;

        public void NotifyExternalFastTraversalStarted()
        {
            FastTraversalActive = true;
            _router.NotifyExternalFastTraversalStarted();
        }

        public void NotifyFastTraversalStopped()
        {
            FastTraversalActive = false;
            _router.NotifyFastTraversalStopped();
        }

        private void Update()
        {
            _rawSamples.Clear();

            if (UnityEngine.Input.touchCount > 0)
            {
                for (var i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    var touch = UnityEngine.Input.GetTouch(i);
                    _rawSamples.Add(new PointerSample(
                        touch.fingerId,
                        touch.position.x,
                        touch.position.y,
                        ConvertPhase(touch.phase)));
                }
            }
            else
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                AddMouseFallback();
#endif
            }

            ProcessRawSamples(
                _rawSamples,
                Screen.width,
                Screen.height,
                Time.realtimeSinceStartupAsDouble);
        }

        public NovelInputAction ProcessRawSamples(
            IReadOnlyList<PointerSample> rawSamples,
            float screenWidth,
            float screenHeight,
            double nowSeconds)
        {
            var action = _router.ProcessRawFrame(
                rawSamples,
                sample => IsUiHit(sample, screenHeight),
                screenWidth,
                screenHeight,
                nowSeconds,
                FastTraversalActive,
                CanInterceptUiForFastStop);

            if (action != NovelInputAction.None)
            {
                ActionRaised?.Invoke(action);
            }

            return action;
        }

        private bool IsUiHit(PointerSample sample, float screenHeight)
        {
            if (UiHitTest == null)
            {
                return false;
            }

            return UiHitTest(new Vector2(sample.X, screenHeight - sample.Y));
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                ResetTouchState();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                ResetTouchState();
            }
        }

        public void ResetTouchState()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            _mouseIsDown = false;
#endif
            _rawSamples.Clear();
            _router.Reset();
        }

#if UNITY_EDITOR || UNITY_STANDALONE
        private void AddMouseFallback()
        {
            var position = UnityEngine.Input.mousePosition;
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _mouseIsDown = true;
                _rawSamples.Add(new PointerSample(0, position.x, position.y, PointerPhase.Began));
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                _mouseIsDown = false;
                _rawSamples.Add(new PointerSample(0, position.x, position.y, PointerPhase.Ended));
            }
            else if (_mouseIsDown)
            {
                _rawSamples.Add(new PointerSample(0, position.x, position.y, PointerPhase.Stationary));
            }
        }
#endif

        private static PointerPhase ConvertPhase(UnityEngine.TouchPhase phase)
        {
            switch (phase)
            {
                case UnityEngine.TouchPhase.Began:
                    return PointerPhase.Began;
                case UnityEngine.TouchPhase.Moved:
                    return PointerPhase.Moved;
                case UnityEngine.TouchPhase.Stationary:
                    return PointerPhase.Stationary;
                case UnityEngine.TouchPhase.Ended:
                    return PointerPhase.Ended;
                default:
                    return PointerPhase.Canceled;
            }
        }
    }
}
