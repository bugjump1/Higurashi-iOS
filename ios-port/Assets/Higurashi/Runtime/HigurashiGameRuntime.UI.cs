using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Higurashi.IOS.Buriko;
using Higurashi.IOS.Compatibility;
using Higurashi.IOS.Persistence;
using Higurashi.IOS.Playback;
using Higurashi.IOS.Runtime.Buriko;
using Higurashi.IOS.Runtime.Diagnostics;
using UnityEngine;

namespace Higurashi.IOS.Runtime
{
    public sealed partial class HigurashiGameRuntime
    {
        private GUIStyle _pcButtonStyle;
        private GUIStyle _pcSmallButtonStyle;
        private GUIStyle _historyStyle;
        private GUIStyle _panelTitleStyle;
        private GUIStyle _saveSummaryStyle;
        private GUIStyle _tipCardStyle;
        private GUIStyle _slotStyle;
        private GUIStyle _sliderStyle;
        private GUIStyle _sliderThumbStyle;
        private GUIStyle _sectionHeaderStyle;
        private GUIStyle _toastStyle;
        private GUIStyle _portTitleStyle;
        private GUIStyle _portSubtitleStyle;
        private GUIStyle _importTitleStyle;
        private GUIStyle _importStepStyle;
        private GUIStyle _importStatusStyle;
        private GUIStyle _importPercentStyle;
        private GUIStyle _importDetailStyle;
        private GUIStyle _importDetailRightStyle;
        private Texture2D _buttonNormal;
        private Texture2D _buttonHover;
        private Texture2D _buttonActive;
        private Texture2D _roundedPanel;
        private Texture2D _sliderTrack;
        private Texture2D _sliderFill;
        private Texture2D _sliderThumb;
        private Texture2D _sectionHeader;
        private Texture2D _transparent;
        private Texture2D _creditsSeriesLogo;
        private Texture2D _creditsChapterTitle;
        private Material _maskedTransitionMaterial;
        private Material _negativeMaterial;
        private Material _filmMaterial;
        private Material _layerFilterMaterial;
        private Font _uiFont;
        private float _styledForHeight;
        private string _toast = string.Empty;
        private float _toastUntil;
        private int _deleteConfirmSlot = -1;
        private bool _returnTitleConfirm;
        private bool _extrasVisible;
        private bool _chapterJumpVisible;
        private readonly List<string> _chapterJumpSections = new List<string>();
        private Vector2 _chapterJumpScroll;
        private Vector2 _settingsScroll;
        private readonly ChapterCompletionAutoSaveTracker _tipsChapterAutoSaveTracker =
            new ChapterCompletionAutoSaveTracker();
        private int _portCreditTapCount;
        private float _portCreditTapDeadline;

        private bool IsModalVisible =>
            _settingsVisible || _helpVisible || _systemMenuVisible || _saveLoadVisible ||
            _extrasVisible || _chapterJumpVisible || _badEndingDecisionVisible ||
            _fragment51ContinuationNoticeVisible;

        private float UiScale => Mathf.Clamp(GetGuiSafeArea().height / 900f, 0.8f, 2.2f);

        private void OnGUI()
        {
            EnsureStyles();
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _solidWhite);
            GUI.color = Color.white;

            if (_runtime == null)
            {
                DrawImportScreen();
                DrawToast();
                return;
            }

            DrawPresentation();
            if (_host.MovieVisible)
            {
                if (_host.MovieTexture != null)
                {
                    GUI.DrawTexture(GetContentRect(), _host.MovieTexture, ScaleMode.ScaleToFit, true);
                }
                return;
            }

            if (_runtime.BlockReason == BurikoBlockReason.Faulted)
            {
                var faultPanel = Inset(GetGuiSafeArea(), 32f * UiScale);
                DrawPanel(faultPanel, new Color(0.15f, 0f, 0f, 0.96f));
                var buttonHeight = Mathf.Max(44f, 48f * UiScale);
                var buttonWidth = Mathf.Clamp(faultPanel.width * 0.34f, 200f * UiScale, 320f * UiScale);
                var labelRect = new Rect(
                    faultPanel.x + 20f * UiScale,
                    faultPanel.y + 20f * UiScale,
                    faultPanel.width - 40f * UiScale,
                    Mathf.Max(40f, faultPanel.height - buttonHeight - 56f * UiScale));
                GUI.Label(labelRect, _runtimeStatus, _statusStyle);
                if (PcButton(new Rect(
                        faultPanel.center.x - buttonWidth * 0.5f,
                        faultPanel.yMax - buttonHeight - 20f * UiScale,
                        buttonWidth,
                        buttonHeight), "重新选择数据包", true))
                {
                    AbandonFailedInitialization(_runtimeStatus);
                    BeginDataPackSelection();
                }
            }
            else if (_host.CreditsVisible)
            {
                DrawCreditsScreen();
            }
            else if (_badEndingDecisionVisible)
            {
                DrawBadEndingDecision();
            }
            else if (_host.TitleVisible)
            {
                DrawTitleScreen();
            }
            else if (_host.TipsChapterVisible)
            {
                DrawTipsChapterScreen();
            }
            else if (_host.TipsListVisible)
            {
                DrawTipsListScreen();
            }
            else if (_host.FragmentChapterVisible)
            {
                DrawFragmentChapterScreen();
            }
            else if (_host.FragmentListVisible)
            {
                DrawFragmentListScreen();
            }
            else if (_host.ChapterPreviewVisible)
            {
                DrawChapterPreviewControls();
            }
            else
            {
                if (_host.ChoiceVisible)
                {
                    DrawChoices();
                }
                else if (_host.GameplayUiVisible && _host.HistoryVisible)
                {
                    DrawHistory();
                }
                else if (_host.GameplayUiVisible && _host.WindowVisible)
                {
                    if (_host.SavingEnabled || _host.TipReading)
                    {
                        DrawMessageWindow();
                    }
                    else
                    {
                        DrawCinematicDialogue();
                    }
                }

                if (_host.GameplayUiVisible)
                {
                    DrawGameplayControls();
                }
                if (_systemMenuVisible)
                {
                    DrawSystemMenu();
                }
                else if (_saveLoadVisible)
                {
                    DrawSaveLoadScreen();
                }
                else if (_settingsVisible)
                {
                    DrawSettings(GetGuiSafeArea());
                }
                else if (_helpVisible)
                {
                    DrawHelpScreen();
                }
            }

            DrawToast();
        }

        private void DrawPresentation()
        {
            var content = GetPresentationContentRect();
            var screenScale = content.height / 480f;
            var backgroundProgress = _host.BackgroundTransitionProgress;
            var previousSceneContent = GetSceneContentRect(content, _host.PreviousBackgroundTexture);
            var previousSceneScale = previousSceneContent.height / 480f;
            var sceneContent = GetSceneContentRect(content, _host.BackgroundTexture);
            var sceneScale = sceneContent.height / 480f;
            if (_host.PreviousBackgroundTexture != null && backgroundProgress < 1f)
            {
                DrawBackgroundTexture(content, _host.PreviousBackgroundTexture, 1f);
                _orderedLayers.Clear();
                for (var i = 0; i < _host.PreviousSceneLayers.Count; i++)
                {
                    if (_host.PreviousSceneLayers[i].Texture != null)
                    {
                        _orderedLayers.Add(_host.PreviousSceneLayers[i]);
                    }
                }
                _orderedLayers.Sort((left, right) => left.Priority.CompareTo(right.Priority));
                for (var i = 0; i < _orderedLayers.Count; i++)
                {
                    var previousLayer = _orderedLayers[i];
                    var layerContent = previousLayer.IsBustshot ? previousSceneContent : content;
                    var isCharacterSprite = IsCharacterSpriteLayer(previousLayer);
                    var layerScale = isCharacterSprite
                        ? GetCharacterSpriteScale(layerContent)
                        : previousLayer.IsBustshot ? previousSceneScale : screenScale;
                    previousLayer.GetRenderState(out var x, out var y, out var z, out var alpha);
                    DrawPresentationTexture(layerContent, previousLayer.Texture, x, y, z,
                        alpha * (1f - backgroundProgress),
                        previousLayer.IsCentered, layerScale, false,
                        previousLayer.OverrideWidth, previousLayer.OverrideHeight,
                        previousLayer.Filter, previousLayer.Id != 1000 || _host.FilmAppliesToFace,
                        bottomAnchor: isCharacterSprite,
                        requestedName: previousLayer.TextureName);
                }
            }
            if (_host.BackgroundTexture != null)
            {
                if (_host.BackgroundTransitionMask != null &&
                    _host.PreviousBackgroundTexture != null && backgroundProgress < 1f)
                {
                    DrawMaskedBackgroundTexture(content, _host.BackgroundTexture,
                        _host.BackgroundTransitionMask, backgroundProgress, 0.45f);
                }
                else
                {
                    DrawBackgroundTexture(content, _host.BackgroundTexture,
                        _host.PreviousBackgroundTexture != null ? backgroundProgress : 1f);
                }
            }

            _orderedLayers.Clear();
            foreach (var pair in _host.Layers)
            {
                if (pair.Value.Texture != null)
                {
                    _orderedLayers.Add(pair.Value);
                }
            }
            _orderedLayers.Sort((left, right) => left.Priority.CompareTo(right.Priority));

            // The PC engine renders in a 640x480 coordinate space and clamps tall
            // textures to 480 units before applying the script's Z scale.
            for (var i = 0; i < _orderedLayers.Count; i++)
            {
                var layer = _orderedLayers[i];
                var layerContent = layer.IsBustshot ? sceneContent : content;
                var isCharacterSprite = IsCharacterSpriteLayer(layer);
                var layerScale = isCharacterSprite
                    ? GetCharacterSpriteScale(layerContent)
                    : layer.IsBustshot ? sceneScale : screenScale;
                if (IsFullFrameBlack(layer.TextureName))
                {
                    DrawFullFrameBlackLayer(content, layer);
                    continue;
                }
                if (_host.EndrollVisible && IsEndrollTexture(layer.TextureName))
                {
                    DrawEndrollTexture(content, layer);
                    continue;
                }
                if (layer.PreviousTexture != null && layer.TransitionProgress < 1f)
                {
                    if (IsFullFrameBlack(layer.PreviousTexture.name))
                    {
                        var previousColor = GUI.color;
                        GUI.color = new Color(1f, 1f, 1f,
                            layer.PreviousAlpha * (1f - layer.TransitionProgress));
                        GUI.DrawTexture(content, layer.PreviousTexture,
                            ScaleMode.StretchToFill, true);
                        GUI.color = previousColor;
                    }
                    else
                    {
                        var previousIsCharacterSprite =
                            RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath(
                                layer.PreviousTexture.name);
                        var previousLayerContent = layer.PreviousIsBustshot
                            ? previousSceneContent
                            : content;
                        var previousLayerScale = previousIsCharacterSprite
                            ? GetCharacterSpriteScale(previousLayerContent)
                            : layer.PreviousIsBustshot
                                ? previousSceneScale
                                : screenScale;
                        DrawPresentationTexture(previousLayerContent, layer.PreviousTexture,
                            layer.PreviousX, layer.PreviousY, layer.PreviousZ,
                            layer.PreviousAlpha * (1f - layer.TransitionProgress),
                            layer.PreviousIsCentered, previousLayerScale, false,
                            layer.PreviousOverrideWidth, layer.PreviousOverrideHeight,
                            layer.PreviousFilter, layer.Id != 1000 || _host.FilmAppliesToFace,
                            bottomAnchor: previousIsCharacterSprite,
                            requestedName: layer.PreviousTexture.name);
                    }
                }
                layer.GetRenderState(out var layerX, out var layerY, out var layerZ, out var layerAlpha);
                if (layer.MaskTexture != null && layer.TransitionProgress < 1f)
                {
                    var maskProgress = layer.MaskReverse
                        ? 1f - layer.TransitionProgress
                        : layer.TransitionProgress;
                    DrawMaskedPresentationTexture(layerContent, layer.Texture, layer.MaskTexture,
                        layerX, layerY, layerZ, layer.MaskReverse ? layer.FromAlpha : layer.Alpha,
                        layer.IsCentered, layerScale, maskProgress, layer.MaskFuzziness,
                        IsCinemaMatte(layer.TextureName), layer.OverrideWidth, layer.OverrideHeight,
                        layer.Filter, layer.Id != 1000 || _host.FilmAppliesToFace,
                        bottomAnchor: isCharacterSprite,
                        requestedName: layer.TextureName);
                }
                else
                {
                    DrawPresentationTexture(layerContent, layer.Texture, layerX, layerY, layerZ,
                        layerAlpha, layer.IsCentered, layerScale, IsCinemaMatte(layer.TextureName),
                        layer.OverrideWidth, layer.OverrideHeight, layer.Filter,
                        layer.Id != 1000 || _host.FilmAppliesToFace,
                        bottomAnchor: isCharacterSprite,
                        requestedName: layer.TextureName);
                }
            }

            if (_host.FragmentTexture != null && _host.FragmentOpacity > 0f)
            {
                DrawFragmentEffect(content);
            }
        }

        private void DrawFragmentEffect(Rect content)
        {
            var texture = _host.FragmentTexture;
            var opacity = Mathf.Clamp01(_host.FragmentOpacity);
            var time = _host.FragmentAnimationTime;
            var cube = _host.FragmentStyle.IndexOf("Cube", StringComparison.OrdinalIgnoreCase) >= 0;
            var weird = _host.FragmentStyle.IndexOf("Weird", StringComparison.OrdinalIgnoreCase) >= 0;
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            for (var i = 0; i < 6; i++)
            {
                var column = i % 3;
                var row = i / 3;
                var phase = time * (0.24f + i * 0.017f) + i * 1.31f;
                var centerX = content.x + content.width * ((column + 0.5f) / 3f) +
                              Mathf.Sin(phase) * content.width * (weird ? 0.10f : 0.045f);
                var centerY = content.y + content.height * ((row + 0.5f) / 2f) +
                              Mathf.Cos(phase * 0.83f) * content.height * (cube ? 0.035f : 0.07f);
                var width = content.width * (cube ? 0.30f : 0.38f) *
                            (weird ? 0.72f + (i % 3) * 0.16f : 1f);
                var height = content.height * (cube ? 0.42f : 0.56f) *
                             (weird ? 0.78f + (i & 1) * 0.18f : 1f);
                var rect = new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height);
                GUI.matrix = previousMatrix;
                GUIUtility.RotateAroundPivot(Mathf.Sin(phase * 0.7f) * (weird ? 22f : 9f), rect.center);
                GUI.color = new Color(1f, 1f, 1f, opacity * (0.34f + i * 0.045f));
                GUI.DrawTextureWithTexCoords(rect, texture,
                    new Rect(i / 6f, 0f, 1f / 6f, 1f), true);
            }
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void DrawMaskedBackgroundTexture(Rect content, Texture2D texture, Texture2D mask,
            float progress, float fuzziness)
        {
            GetBackgroundGeometry(content, texture, out var destination, out var source);
            DrawMaskedTexture(destination, texture, mask, source, progress, fuzziness, 1f);
        }

        private void DrawBackgroundTexture(Rect content, Texture texture, float alpha)
        {
            GetBackgroundGeometry(content, texture, out var destination, out var source);
            var negativeStrength = _host == null ? 0f : _host.NegativeFilmStrength;
            var filmStrength = _host == null ? 0f : _host.FilmEffectStrength;
            if (filmStrength > 0.0001f)
            {
                DrawTextureWithFilm(destination, texture, source, alpha, filmStrength);
                return;
            }
            if (negativeStrength > 0.0001f)
            {
                DrawTextureWithNegative(destination, texture, source, alpha, negativeStrength);
                return;
            }

            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            GUI.DrawTextureWithTexCoords(destination, texture, source, true);
            GUI.color = previous;
        }

        private void GetBackgroundGeometry(Rect content, Texture texture, out Rect destination,
            out Rect source)
        {
            if (IsFullFrameSceneTexture(texture))
            {
                destination = content;
                source = new Rect(0f, 0f, 1f, 1f);
                return;
            }

            var fitScale = Mathf.Min(content.width / texture.width, content.height / texture.height);
            var width = texture.width * fitScale;
            var height = texture.height * fitScale;
            destination = new Rect(content.center.x - width * 0.5f,
                content.center.y - height * 0.5f, width, height);
            source = new Rect(0f, 0f, 1f, 1f);
        }

        private static bool IsFullFrameSceneTexture(Texture texture)
        {
            return texture != null &&
                   PresentationAspectPolicy.IsFullFrameSceneName(texture.name);
        }

        private Rect GetSceneContentRect(Rect content, Texture texture)
        {
            if (texture == null)
            {
                return content;
            }

            GetBackgroundGeometry(content, texture, out var destination, out _);
            return destination;
        }

        private static bool IsCharacterSpriteLayer(PresentationLayer layer)
        {
            return RyukishiSpritePlacementPolicy.IsSpriteOrPortraitPath(layer.TextureName);
        }

        private float GetCharacterSpriteScale(Rect frame)
        {
            var safe = GetGuiSafeArea();
            return frame.height / 480f * RyukishiSpritePlacementPolicy.ReferenceScaleFactor(
                frame.width, frame.height, safe.width, safe.height);
        }

        private void DrawPresentationTexture(Rect content, Texture2D texture,
            float layerX, float layerY, float layerZ, float alpha, bool centered, float screenScale,
            bool cropTransparentEdges = false, int overrideWidth = 0, int overrideHeight = 0,
            PresentationLayerFilter filter = null, bool applyFilm = true, bool bottomAnchor = false,
            string requestedName = null)
        {
            var canonicalHeight = overrideHeight > 0 ? overrideHeight : Mathf.Min(texture.height, 480f);
            var canonicalWidth = overrideWidth > 0
                ? overrideWidth
                : texture.width * canonicalHeight / texture.height;
            var depthScale = Mathf.Max(0.05f, 1f - layerZ / 400f);
            var width = canonicalWidth * screenScale * depthScale;
            var height = canonicalHeight * screenScale * depthScale;
            float x;
            float y;
            if (centered)
            {
                var decorationName = requestedName ?? texture.name;
                var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
                PresentationAspectPolicy.ResolveDecorationLayer(
                    episode, decorationName, width, height, content.width, content.height,
                    out width, out height, out var decorationOffsetX, out var decorationOffsetY);
                x = content.center.x + layerX * screenScale - width * 0.5f + decorationOffsetX;
                y = content.center.y + layerY * screenScale - height * 0.5f + decorationOffsetY;
            }
            else
            {
                x = content.center.x + layerX * screenScale;
                y = content.center.y + layerY * screenScale;
            }
            if (centered && bottomAnchor && height <= content.height)
            {
                // 立绘锚定脚底：PC 满幅立绘 quad 高=画布高，居中与贴底等价；
                // 立绘缩放改锚 16:9 参考比例后小于帧高，须贴帧底保持脚着地。
                // 特写（z 放大到超出帧高）仍按 PC 居中裁切。
                y = content.yMax - height + layerY * screenScale;
            }
            var previousColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            var destination = new Rect(x, y, width, height);
            var originalDestination = destination;
            var edgeInset = cropTransparentEdges
                ? Mathf.Min(3f / Mathf.Max(1f, texture.height), 0.01f)
                : 0f;
            var source = new Rect(0f, edgeInset, 1f, 1f - edgeInset * 2f);
            if (ClipTextureToBounds(content, ref destination, ref source))
            {
                var wasClipped = !ApproximatelyEqual(originalDestination, destination);
                var filmStrength = applyFilm && _host != null ? _host.FilmEffectStrength : 0f;
                var negativeStrength = applyFilm && _host != null ? _host.NegativeFilmStrength : 0f;
                if (filmStrength > 0.0001f)
                {
                    DrawTextureWithFilm(destination, texture, source, alpha, filmStrength);
                }
                else if (negativeStrength > 0.0001f)
                {
                    DrawTextureWithNegative(destination, texture, source, alpha, negativeStrength);
                }
                else if (filter != null && !filter.IsIdentity)
                {
                    DrawTextureWithLayerFilter(destination, texture, source, alpha, filter);
                }
                else if (!cropTransparentEdges && !wasClipped)
                {
                    GUI.DrawTexture(destination, texture, ScaleMode.StretchToFill, true);
                }
                else
                {
                    GUI.DrawTextureWithTexCoords(destination, texture, source, true);
                }
            }
            GUI.color = previousColor;
        }

        private void DrawMaskedPresentationTexture(Rect content, Texture2D texture, Texture2D mask,
            float layerX, float layerY, float layerZ, float alpha, bool centered,
            float screenScale, float progress, float fuzziness, bool cropTransparentEdges = false,
            int overrideWidth = 0, int overrideHeight = 0, PresentationLayerFilter filter = null,
            bool applyFilm = true, bool bottomAnchor = false, string requestedName = null)
        {
            var canonicalHeight = overrideHeight > 0 ? overrideHeight : Mathf.Min(texture.height, 480f);
            var canonicalWidth = overrideWidth > 0
                ? overrideWidth
                : texture.width * canonicalHeight / texture.height;
            var depthScale = Mathf.Max(0.05f, 1f - layerZ / 400f);
            var width = canonicalWidth * screenScale * depthScale;
            var height = canonicalHeight * screenScale * depthScale;
            var decorationOffsetX = 0f;
            var decorationOffsetY = 0f;
            if (centered)
            {
                var decorationName = requestedName ?? texture.name;
                var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
                PresentationAspectPolicy.ResolveDecorationLayer(
                    episode, decorationName, width, height, content.width, content.height,
                    out width, out height, out decorationOffsetX, out decorationOffsetY);
            }
            var x = centered
                ? content.center.x + layerX * screenScale - width * 0.5f + decorationOffsetX
                : content.center.x + layerX * screenScale;
            var y = centered && bottomAnchor && height <= content.height
                ? content.yMax - height + layerY * screenScale
                : centered
                    ? content.center.y + layerY * screenScale - height * 0.5f + decorationOffsetY
                    : content.center.y + layerY * screenScale;
            var edgeInset = cropTransparentEdges
                ? Mathf.Min(3f / Mathf.Max(1f, texture.height), 0.01f)
                : 0f;
            var destination = new Rect(x, y, width, height);
            var source = new Rect(0f, edgeInset, 1f, 1f - edgeInset * 2f);
            if (ClipTextureToBounds(content, ref destination, ref source))
            {
                DrawMaskedTexture(destination, texture, mask, source, progress, fuzziness, alpha,
                    filter, applyFilm);
            }
        }

        private static bool ClipTextureToBounds(Rect bounds, ref Rect destination, ref Rect source)
        {
            if (destination.width <= 0f || destination.height <= 0f ||
                source.width <= 0f || source.height <= 0f)
            {
                return false;
            }

            var clippedXMin = Mathf.Max(bounds.xMin, destination.xMin);
            var clippedYMin = Mathf.Max(bounds.yMin, destination.yMin);
            var clippedXMax = Mathf.Min(bounds.xMax, destination.xMax);
            var clippedYMax = Mathf.Min(bounds.yMax, destination.yMax);
            if (clippedXMax <= clippedXMin || clippedYMax <= clippedYMin)
            {
                return false;
            }

            var left = (clippedXMin - destination.xMin) / destination.width;
            var right = (destination.xMax - clippedXMax) / destination.width;
            var top = (clippedYMin - destination.yMin) / destination.height;
            var bottom = (destination.yMax - clippedYMax) / destination.height;
            var originalSource = source;
            source = Rect.MinMaxRect(
                originalSource.xMin + originalSource.width * left,
                originalSource.yMin + originalSource.height * bottom,
                originalSource.xMax - originalSource.width * right,
                originalSource.yMax - originalSource.height * top);
            destination = Rect.MinMaxRect(clippedXMin, clippedYMin, clippedXMax, clippedYMax);
            return true;
        }

        private static bool ApproximatelyEqual(Rect left, Rect right)
        {
            return Mathf.Approximately(left.x, right.x) &&
                   Mathf.Approximately(left.y, right.y) &&
                   Mathf.Approximately(left.width, right.width) &&
                   Mathf.Approximately(left.height, right.height);
        }

        private static bool IsCinemaMatte(string textureName)
        {
            return string.Equals(Path.GetFileNameWithoutExtension(textureName), "cinema",
                StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFullFrameBlack(string textureName)
        {
            return string.Equals(Path.GetFileNameWithoutExtension(textureName), "black",
                StringComparison.OrdinalIgnoreCase);
        }

        private void DrawTextureWithNegative(Rect destination, Texture texture, Rect source,
            float alpha, float negativeStrength)
        {
            if (_negativeMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiNegative");
                if (shader != null)
                {
                    _negativeMaterial = new Material(shader);
                }
            }

            if (_negativeMaterial == null)
            {
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                GUI.DrawTextureWithTexCoords(destination, texture, source, true);
                GUI.color = previous;
                return;
            }

            _negativeMaterial.SetFloat("_Strength", Mathf.Clamp01(negativeStrength));
            Graphics.DrawTexture(destination, texture, source, 0, 0, 0, 0,
                new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)), _negativeMaterial);
        }

        private void DrawTextureWithLayerFilter(Rect destination, Texture texture, Rect source,
            float alpha, PresentationLayerFilter filter)
        {
            if (_layerFilterMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiLayerFilter");
                if (shader != null)
                {
                    _layerFilterMaterial = new Material(shader);
                }
            }

            if (_layerFilterMaterial == null || filter == null)
            {
                GUI.DrawTextureWithTexCoords(destination, texture, source, true);
                return;
            }

            _layerFilterMaterial.SetFloat("_FilterRR", filter.Rr / 256f);
            _layerFilterMaterial.SetFloat("_FilterRG", filter.Rg / 256f);
            _layerFilterMaterial.SetFloat("_FilterRB", filter.Rb / 256f);
            _layerFilterMaterial.SetFloat("_FilterGR", filter.Gr / 256f);
            _layerFilterMaterial.SetFloat("_FilterGG", filter.Gg / 256f);
            _layerFilterMaterial.SetFloat("_FilterGB", filter.Gb / 256f);
            _layerFilterMaterial.SetFloat("_FilterBR", filter.Br / 256f);
            _layerFilterMaterial.SetFloat("_FilterBG", filter.Bg / 256f);
            _layerFilterMaterial.SetFloat("_FilterBB", filter.Bb / 256f);
            _layerFilterMaterial.SetFloat("_FilterAlpha", filter.Alpha / 256f);
            Graphics.DrawTexture(destination, texture, source, 0, 0, 0, 0,
                new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)), _layerFilterMaterial);
        }

        private void EnsureEffectMaterials()
        {
            if (_maskedTransitionMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiMaskedTransition");
                if (shader != null) _maskedTransitionMaterial = new Material(shader);
            }
            if (_negativeMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiNegative");
                if (shader != null) _negativeMaterial = new Material(shader);
            }
            if (_filmMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiFilm");
                if (shader != null) _filmMaterial = new Material(shader);
            }
            if (_layerFilterMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiLayerFilter");
                if (shader != null) _layerFilterMaterial = new Material(shader);
            }
        }

        private void DrawTextureWithFilm(Rect destination, Texture texture, Rect source,
            float alpha, float strength)
        {
            if (_filmMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiFilm");
                if (shader != null)
                {
                    _filmMaterial = new Material(shader);
                }
            }

            if (_filmMaterial == null)
            {
                GUI.DrawTextureWithTexCoords(destination, texture, source, true);
                return;
            }

            _filmMaterial.SetFloat("_FilmType", _host.FilmEffectType);
            _filmMaterial.SetColor("_FilmColor", _host.FilmEffectColor);
            _filmMaterial.SetFloat("_FilmStrength", strength);
            Graphics.DrawTexture(destination, texture, source, 0, 0, 0, 0,
                new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)), _filmMaterial);
        }

        private void DrawMaskedTexture(Rect destination, Texture texture, Texture mask, Rect source,
            float progress, float fuzziness, float alpha,
            PresentationLayerFilter filter = null, bool applyFilm = true)
        {
            if (_maskedTransitionMaterial == null)
            {
                var shader = Resources.Load<Shader>("HigurashiMaskedTransition");
                if (shader != null)
                {
                    _maskedTransitionMaterial = new Material(shader);
                }
            }

            if (_maskedTransitionMaterial == null || mask == null)
            {
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * progress));
                GUI.DrawTextureWithTexCoords(destination, texture, source, true);
                GUI.color = previous;
                return;
            }

            _maskedTransitionMaterial.SetTexture("_MaskTex", mask);
            _maskedTransitionMaterial.SetFloat("_Progress", Mathf.Clamp01(progress));
            _maskedTransitionMaterial.SetFloat("_Fuzziness", Mathf.Max(0.001f, fuzziness));
            var filmStrength = applyFilm && _host != null ? _host.FilmEffectStrength : 0f;
            var negativeStrength = applyFilm && filmStrength <= 0.0001f && _host != null
                ? _host.NegativeFilmStrength
                : 0f;
            var filterEnabled = filmStrength <= 0.0001f && negativeStrength <= 0.0001f &&
                filter != null && !filter.IsIdentity;
            _maskedTransitionMaterial.SetFloat("_FilmType", _host == null ? 0f : _host.FilmEffectType);
            _maskedTransitionMaterial.SetColor("_FilmColor",
                _host == null ? Color.white : _host.FilmEffectColor);
            _maskedTransitionMaterial.SetFloat("_FilmStrength", filmStrength);
            _maskedTransitionMaterial.SetFloat("_FilterEnabled", filterEnabled ? 1f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterRR", filterEnabled ? filter.Rr / 256f : 1f);
            _maskedTransitionMaterial.SetFloat("_FilterRG", filterEnabled ? filter.Rg / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterRB", filterEnabled ? filter.Rb / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterGR", filterEnabled ? filter.Gr / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterGG", filterEnabled ? filter.Gg / 256f : 1f);
            _maskedTransitionMaterial.SetFloat("_FilterGB", filterEnabled ? filter.Gb / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterBR", filterEnabled ? filter.Br / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterBG", filterEnabled ? filter.Bg / 256f : 0f);
            _maskedTransitionMaterial.SetFloat("_FilterBB", filterEnabled ? filter.Bb / 256f : 1f);
            _maskedTransitionMaterial.SetFloat("_FilterAlpha", filterEnabled ? filter.Alpha / 256f : 1f);
            _maskedTransitionMaterial.SetFloat("_NegativeStrength", negativeStrength);
            Graphics.DrawTexture(destination, texture, source, 0, 0, 0, 0,
                new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)), _maskedTransitionMaterial);
        }

        private void DrawChapterPreviewControls()
        {
            // The localized scenario texture already contains the PC labels and
            // artwork.  Keep those visuals untouched and place touch targets over
            // its “开始” and “退出” rows.
            var content = GetContentRect();
            var scale = UiScale;
            var width = Mathf.Clamp(content.width * 0.24f, 190f * scale, 330f * scale);
            var height = Mathf.Clamp(content.height * 0.065f, 42f * scale, 62f * scale);
            var x = content.x + content.width * 0.075f;
            var y = content.y + content.height * 0.785f;
            if (PcButton(new Rect(x, y, width, height), "开始"))
            {
                ResolveChapterPreview(true);
            }
            if (PcButton(new Rect(x, y + height + 9f * scale, width, height), "退出"))
            {
                ResolveChapterPreview(false);
            }
        }

        private void ResolveChapterPreview(bool start)
        {
            if (_runtime == null || _host == null || !_host.ResolveChapterPreview(start, _runtime.Memory))
            {
                return;
            }
            _runtime.ResumeInput();
            SuppressInput();
            if (!DriveRuntime(false))
            {
                return;
            }
            CaptureDialogueCheckpoint();
        }

        private void DrawTipsChapterScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }

            UnlockTipsMenu();
            var currentChapter = ChapterProgressCount(_host.CurrentChapterNumber);
            UnlockTipsThroughChapter(currentChapter);
            TryPersistChapterJumpUnlockProgress(currentChapter);

            var safe = GetGuiSafeArea();
            FillRect(safe, Color.black);
            var scale = UiScale;
            // This checkpoint is deliberately independent of the optional
            // auto-save setting: reaching the PC chapter screen must never
            // make the player lose the completed chapter.
            if (_tipsChapterAutoSaveTracker.TryRecordAutoSave(
                    currentChapter, SaveChapterCompletionProgress))
            {
                ShowToast(SaveFlowPolicy.SaveResultToast(
                    _lastChapterCompletionSaveResult, "已自动保存本章节进度"));
            }
            var entries = _host.GetNewChapterTips(_runtime.Memory);
            var width = Mathf.Min(safe.width * 0.34f, 470f * scale);
            var height = 62f * scale;
            var gap = 22f * scale;
            var totalHeight = height * 4f + gap * 3f;
            var x = safe.center.x - width * 0.5f;
            var y = safe.center.y - totalHeight * 0.5f;
            if (entries.Count > 0 && PcButton(new Rect(x, y, width, height), "新的 TIPS", true))
            {
                EnterChapterTips(false);
            }
            else if (entries.Count == 0)
            {
                DrawDisabledPcButton(new Rect(x, y, width, height), "新的 TIPS", true);
            }
            y += height + gap;
            if (PcButton(new Rect(x, y, width, height), "所有的 TIPS", true))
            {
                EnterChapterTips(true);
            }
            y += height + gap;
            if (PcButton(new Rect(x, y, width, height), "保存与载入", true))
            {
                _saveLoadVisible = true;
                SuppressInput();
            }
            y += height + gap;
            if (PcButton(new Rect(x, y, width, height), "继续", true))
            {
                ContinuePastTips();
            }
            GUI.Label(new Rect(safe.x, y + height + 18f * scale,
                    safe.width, 48f * scale),
                "按“继续”进入下一章；之后仍可从主菜单的“追加内容”打开 TIPS。",
                _panelTitleStyle);
        }

        private void DrawTipsListScreen()
        {
            var safe = GetGuiSafeArea();
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }

            var scale = UiScale;
            FillRect(safe, Color.black);
            var content = GetContentRect();
            var panel = new Rect(content.x + content.width * 0.03f, content.y + content.height * 0.035f,
                content.width * 0.94f, content.height * 0.93f);
            FillRect(panel, new Color(0.025f, 0.025f, 0.028f, 0.98f));
            DrawSectionHeader(panel, _host.TipsLibraryStandalone ? "TIPS 菜单" : "TIPS");
            var entries = _host.GetVisibleTips(_runtime.Memory);
            var pageCount = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 8f));
            var page = Mathf.Clamp(_host.TipsPage, 0, pageCount - 1);
            var horizontalPadding = Mathf.Max(16f, 24f * scale);
            var footerHeight = Mathf.Max(40f, 34f * scale);
            var footerBottomPadding = Mathf.Max(8f, 12f * scale);
            var footerY = panel.yMax - footerBottomPadding - footerHeight;
            var gridTop = panel.y + Mathf.Max(54f, 70f * scale);
            var sectionGap = Mathf.Max(8f, 12f * scale);
            var bodyBottom = footerY - sectionGap;
            var availableBodyHeight = Mathf.Max(120f, bodyBottom - gridTop);
            var gridHeight = Mathf.Min(panel.height * 0.44f, availableBodyHeight * 0.54f);
            gridHeight = Mathf.Max(Mathf.Min(96f, availableBodyHeight * 0.5f), gridHeight);
            var grid = new Rect(panel.x + horizontalPadding, gridTop,
                panel.width - horizontalPadding * 2f, gridHeight);
            var gap = Mathf.Max(7f, 10f * scale);
            var cardWidth = (grid.width - gap * 3f) / 4f;
            var cardHeight = (grid.height - gap) * 0.5f;
            var first = page * 8;
            for (var i = 0; i < 8; i++)
            {
                var index = first + i;
                if (index >= entries.Count)
                {
                    break;
                }
                var card = new Rect(grid.x + (i % 4) * (cardWidth + gap),
                    grid.y + (i / 4) * (cardHeight + gap), cardWidth, cardHeight);
                DrawTipEntry(card, entries[index]);
            }

            var selected = _host.GetSelectedTip();
            var info = new Rect(panel.x + horizontalPadding, grid.yMax + sectionGap,
                panel.width - horizontalPadding * 2f,
                Mathf.Max(1f, bodyBottom - grid.yMax - sectionGap));
            FillRect(info, new Color(0f, 0f, 0f, 0.36f));
            if (selected == null)
            {
                GUI.Label(Inset(info, 16f * scale), "轻触一条 TIPS 查看；再次轻触即可阅读。", _statusStyle);
            }
            else
            {
                var detail = "TIPS " + (selected.Id + 1).ToString("00") + "\n" + selected.DisplayTitle +
                    "\n简介：" + (string.IsNullOrWhiteSpace(selected.Description)
                        ? "再次轻触此预览框进入阅读。"
                        : selected.Description);
                var detailPaddingX = Mathf.Max(10f, 16f * scale);
                var detailPaddingY = Mathf.Max(7f, 10f * scale);
                var detailRect = new Rect(info.x + detailPaddingX, info.y + detailPaddingY,
                    info.width - detailPaddingX * 2f, info.height - detailPaddingY * 2f);
                GUI.Label(detailRect, detail,
                    FitWrappedLabelStyle(_panelTitleStyle, detail, detailRect,
                        Mathf.Max(14, Mathf.RoundToInt(15f * scale))));
            }

            var navWidth = Mathf.Min(150f * scale, panel.width * 0.17f);
            if (page > 0 && PcButton(new Rect(panel.xMax - navWidth * 2f - 38f * scale,
                    footerY, navWidth, footerHeight),
                    "上一页", true))
            {
                _host.ChangeTipsPage(-1, _runtime.Memory);
                SuppressInput();
            }
            if (page < pageCount - 1 && PcButton(new Rect(panel.xMax - navWidth - 26f * scale,
                    footerY, navWidth, footerHeight), "下一页", true))
            {
                _host.ChangeTipsPage(1, _runtime.Memory);
                SuppressInput();
            }
            GUI.Label(new Rect(panel.center.x - 70f * scale, footerY, 140f * scale, footerHeight),
                (page + 1) + " / " + pageCount, _panelTitleStyle);
            if (PcButton(new Rect(panel.x + 18f * scale, footerY,
                    160f * scale, footerHeight), "关闭", true))
            {
                ExitTipsLibrary();
            }
        }

        private void DrawFullFrameBlackLayer(Rect content, PresentationLayer layer)
        {
            var progress = layer.TransitionProgress;
            if (layer.PreviousTexture != null && progress < 1f &&
                !IsFullFrameBlack(layer.PreviousTexture.name))
            {
                DrawPresentationTexture(content, layer.PreviousTexture,
                    layer.PreviousX, layer.PreviousY, layer.PreviousZ,
                    layer.PreviousAlpha * (1f - progress), layer.PreviousIsCentered,
                    content.height / 480f, false,
                    layer.PreviousOverrideWidth, layer.PreviousOverrideHeight);
            }

            layer.GetRenderState(out _, out _, out _, out var alpha);
            if (layer.MaskTexture != null && progress < 1f)
            {
                var maskProgress = layer.MaskReverse ? 1f - progress : progress;
                DrawMaskedTexture(content, layer.Texture, layer.MaskTexture,
                    new Rect(0f, 0f, 1f, 1f), maskProgress,
                    layer.MaskFuzziness, layer.MaskReverse ? layer.FromAlpha : layer.Alpha);
                return;
            }

            var previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            GUI.DrawTexture(content, layer.Texture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private void DrawTipEntry(Rect rect, HigurashiTipDefinition entry)
        {
            var selected = _host.SelectedTipId == entry.Id;
            FillRect(rect, new Color(0.12f, 0.015f, 0.015f, 0.96f));
            var preview = _host.GetTipPreview(entry, _runtime.Memory, selected);
            if (preview != null)
            {
                GUI.DrawTexture(rect, preview, ScaleMode.ScaleToFit, true);
                FillRect(rect, new Color(0f, 0f, 0f, selected ? 0.04f : 0.16f));
            }
            else
            {
                FillRect(rect, new Color(0.12f, 0.015f, 0.015f, 0.88f));
            }
            var caption = new Rect(rect.x, rect.y + rect.height * 0.58f,
                rect.width, rect.height * 0.42f);
            FillRect(caption, new Color(0f, 0f, 0f, selected ? 0.68f : 0.78f));
            var label = "TIPS " + (entry.Id + 1).ToString("00") + "\n" + entry.DisplayTitle;
            GUI.Label(Inset(caption, 4f * UiScale), label, _tipCardStyle);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                if (selected)
                {
                    StartSelectedTip();
                }
                else
                {
                    _host.SelectTip(entry.Id, _runtime.Memory);
                    SuppressInput();
                }
            }
        }

        private void DrawExtrasScreen(Rect safe)
        {
            var scale = UiScale;
            FillRect(safe, Color.black);
            var panel = new Rect(safe.x + safe.width * 0.16f, safe.y + safe.height * 0.12f,
                safe.width * 0.68f, safe.height * 0.76f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "追加内容");

            if (_chapterJumpSections.Count == 0 && _host != null)
            {
                _chapterJumpSections.AddRange(_host.GetChapterJumpSections());
            }

            var width = Mathf.Min(panel.width * 0.66f, 520f * scale);
            var height = 58f * scale;
            var gap = 14f * scale;
            var x = panel.center.x - width * 0.5f;
            var buttonCount = IsBonusContentUnlocked ? 4 : 3;
            var groupHeight = buttonCount * height + (buttonCount - 1) * gap;
            var y = panel.center.y - groupHeight * 0.5f;
            var unlocked = Mathf.Max(ChapterProgressCount(_host.CurrentChapterNumber),
                PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0));
            if (_chapterJumpSections.Count > 0 && unlocked > 0 &&
                PcButton(new Rect(x, y, width, height), "章节跳跃", true))
            {
                _chapterJumpVisible = true;
                SuppressInput();
            }
            else if (_chapterJumpSections.Count == 0 || unlocked <= 0)
            {
                DrawDisabledPcButton(new Rect(x, y, width, height), "章节跳跃", true);
            }

            y += height + gap;
            var tipsUnlockedChapter = GetTipsUnlockedChapter();
            var hasUnlockedTips = _host.HasUnlockedTips(
                _runtime.Memory, tipsUnlockedChapter);
            if (hasUnlockedTips &&
                PcButton(new Rect(x, y, width, height), "查看 TIPS", true))
            {
                OpenTipsLibrary();
            }
            else if (!hasUnlockedTips)
            {
                DrawDisabledPcButton(new Rect(x, y, width, height),
                    "查看 TIPS（未解锁）", true);
            }
            y += height + gap;
            if (IsBonusContentUnlocked)
            {
                if (PcButton(new Rect(x, y, width, height), BonusContentName, true))
                {
                    StartBonusContent();
                }
                y += height + gap;
            }
            if (PcButton(new Rect(x, y, width, height), "返回", true))
            {
                _extrasVisible = false;
                _chapterJumpVisible = false;
                SuppressInput();
            }
        }

        private void DrawChapterJumpScreen(Rect safe)
        {
            var scale = UiScale;
            FillRect(safe, Color.black);
            var panel = new Rect(safe.x + safe.width * 0.10f, safe.y + safe.height * 0.06f,
                safe.width * 0.80f, safe.height * 0.88f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "章节跳跃");

            if (_chapterJumpSections.Count == 0 && _host != null)
            {
                _chapterJumpSections.AddRange(_host.GetChapterJumpSections());
            }

            var unlocked = Mathf.Clamp(Mathf.Max(ChapterProgressCount(_host.CurrentChapterNumber),
                PlayerPrefs.GetInt(ChapterJumpUnlockedKey, 0)), 0, _chapterJumpSections.Count);
            var list = new Rect(panel.x + 30f * scale, panel.y + 72f * scale,
                panel.width - 60f * scale, panel.height - 142f * scale);
            if (unlocked <= 0)
            {
                GUI.Label(Inset(list, 18f * scale), "完成章节后，这里会显示可跳转的章节。", _dialogueStyle);
            }
            else
            {
                var gap = 10f * scale;
                var columns = safe.width < 700f * scale ? 1 : 2;
                var rowHeight = 52f * scale;
                var rows = Mathf.CeilToInt(unlocked / (float)columns);
                var content = new Rect(0f, 0f, list.width, rows * (rowHeight + gap));
                _chapterJumpScroll = GUI.BeginScrollView(list, _chapterJumpScroll, content);
                for (var i = 0; i < unlocked; i++)
                {
                    var section = _chapterJumpSections[i];
                    var label = "第" + (i + 1) +
                                (HigurashiActiveChapter.Profile.EpisodeNumber >= 5 ? "章" : "天");
                    var column = i % columns;
                    var row = i / columns;
                    var button = new Rect(column * (list.width / columns) + gap * 0.5f,
                        row * (rowHeight + gap), list.width / columns - gap, rowHeight);
                    if (PcButton(button, HigurashiActiveChapter.Profile.ChineseChapterTitle + " " + label,
                            true))
                    {
                        StartChapterJump(section);
                    }
                }
                GUI.EndScrollView();
            }

            if (PcButton(new Rect(panel.center.x - 145f * scale, panel.yMax - 52f * scale,
                    290f * scale, 38f * scale), "返回", true))
            {
                _chapterJumpVisible = false;
                SuppressInput();
            }
        }

        private void StartChapterJump(string section)
        {
            if (_runtime == null || _host == null || string.IsNullOrWhiteSpace(section) ||
                !_host.StartFromTitle(_runtime.Memory, allowChapterPreview: false))
            {
                return;
            }

            try
            {
                _runtime.Memory.ResetLocalFlags();
                _runtime.Memory.SetLocalFlag("TipsMode", 0);
                _runtime.Memory.SetLocalFlag("LOCALWORK_NO_RESULT", 0);
                var chapterIndex = _chapterJumpSections.IndexOf(section);
                var runtimeSection = section;
                var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
                if (EpisodeChapterJumpMap.TryGetFlowJumpValue(episode, section, out var jumpValue))
                {
                    _runtime.Memory.SetLocalFlag("s_jump", jumpValue);
                    _runtime.Memory.SetLocalFlag("ChapterNumber",
                        EpisodeChapterJumpMap.StartingScriptChapterNumber(episode, chapterIndex));
                    runtimeSection = "Game";
                }
                else if (chapterIndex >= 0)
                {
                    _runtime.Memory.SetLocalFlag("ChapterNumber",
                        EpisodeChapterJumpMap.StartingScriptChapterNumber(episode, chapterIndex));
                }
                _host.StopAllAudio();
                _host.PrepareForChapterJump();
                _autoPlayback.StopAll(_fastTraversal);
                _activeFragmentId = -1;
                _pendingFragment50ContinuationAutoSave = false;
                _tipsChapterAutoSaveTracker.ResetForNewStoryLifecycle();
                _tipsLibraryReturnCheckpoint = null;
                _tipsSuspendedTimeline = null;
                _standaloneTipsTitleCheckpoint = null;
                _bonusContentReturnCheckpoint = null;
                ClearTimelineForBoundary();
                ResetStoryChoiceState();
                _runtime.JumpToSectionFromUi(runtimeSection);
                HigurashiDiagnosticLog.Info("ChapterJump",
                    "Started section=" + runtimeSection + " token=" + section +
                    " chapterIndex=" + chapterIndex);
                CloseAllModals();
                SuppressInput();
                if (!DriveRuntime(false))
                {
                    return;
                }
                CaptureDialogueCheckpoint();
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to jump to chapter " + section + ": " + exception.Message);
                ShowToast("章节跳跃失败");
            }
        }

        private void DrawFragmentChapterScreen()
        {
            var safe = GetGuiSafeArea();
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }

            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.14f, safe.y + safe.height * 0.13f,
                safe.width * 0.72f, safe.height * 0.74f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "碎片编织");
            var text =
                "剧情将在这里进入碎片编织流程。\n\n" +
                "进入碎片列表后，先轻触碎片查看解锁条件；\n" +
                "满足条件的碎片可以阅读，读完会推动后续可阅读内容。\n\n" +
                "所有可读碎片都需要依次阅读，不会出现选错路线。";
            GUI.Label(new Rect(panel.x + 42f * scale, panel.y + 86f * scale,
                panel.width - 84f * scale, panel.height - 210f * scale), text, _dialogueStyle);

            var buttonWidth = Mathf.Min(360f * scale, panel.width * 0.42f);
            var buttonHeight = 46f * scale;
            var buttonY = panel.yMax - buttonHeight - 30f * scale;
            var left = panel.center.x - buttonWidth - 12f * scale;
            if (PcButton(new Rect(left, buttonY, buttonWidth, buttonHeight), "进入碎片列表", true))
            {
                EnterFragmentList();
            }
            if (PcButton(new Rect(panel.center.x + 12f * scale, buttonY,
                    buttonWidth, buttonHeight), "保存与载入", true))
            {
                _saveLoadVisible = true;
                SuppressInput();
            }
        }

        private void DrawFragmentListScreen()
        {
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }

            // The script supplies the current kakera_back scene. Keep it visible.
            var panel = GetContentRect();
            var scale = Mathf.Min(UiScale, panel.height / 768f);
            var selected = _host.GetSelectedFragment();
            var heading = selected == null ? "碎片之海" : selected.Id.ToString("00") + "　" + selected.Title;
            var headingRect = new Rect(panel.x + panel.width * 0.18f, panel.y + panel.height * 0.04f,
                panel.width * 0.64f, panel.height * 0.11f);
            DrawShadowLabel(headingRect, heading, FitWrappedLabelStyle(_panelTitleStyle, heading, headingRect, 14));
            var tutorialPending = PlayerPrefs.GetInt(FragmentTutorialSeenKey, 0) == 0;
            var continuationNoticePending = _fragment51ContinuationNoticeVisible;
            var previousGuiEnabled = GUI.enabled;
            if (tutorialPending || continuationNoticePending)
            {
                GUI.enabled = false;
            }

            var entries = _host.GetVisibleFragments(_runtime.Memory);
            var pageCount = Mathf.Max(1, Mathf.CeilToInt(entries.Count / 8f));
            var page = Mathf.Clamp(_host.FragmentPage, 0, pageCount - 1);
            var unit = Mathf.Min(panel.width / 1024f, panel.height / 768f);
            var gridX = panel.center.x - 504f * unit;
            var gridY = panel.y + 149f * unit;
            const int columns = 4;
            var first = page * 8;
            for (var i = 0; i < 8; i++)
            {
                var entryIndex = first + i;
                if (entryIndex >= entries.Count)
                {
                    break;
                }
                var column = i % columns;
                var row = i / columns;
                var card = new Rect(gridX + column * 256f * unit,
                    gridY + row * 176f * unit, 240f * unit, 150f * unit);
                DrawFragmentEntry(card, entries[entryIndex]);
            }

            var footerHeight = Mathf.Max(44f, 46f * scale);
            var footerY = panel.yMax - footerHeight - 18f * scale;
            var infoTop = gridY + 338f * unit;
            var info = new Rect(panel.x + 18f * scale, infoTop,
                panel.width - 36f * scale, footerY - infoTop - 12f * scale);
            DrawFragmentDetails(info);

            var sideInset = 22f * scale;
            var sideGap = 12f * scale;
            var desiredNavWidth = Mathf.Min(142f * scale, panel.width * 0.18f);
            var minimumCenterWidth = 3f * 82f * scale + 2f * 6f * scale;
            var maximumNavWidth = (panel.width - sideInset * 2f - sideGap * 2f - minimumCenterWidth) * 0.5f;
            var navWidth = Mathf.Min(desiredNavWidth, Mathf.Max(1f, maximumNavWidth));
            var previousRect = new Rect(panel.x + sideInset, footerY, navWidth, footerHeight);
            var nextRect = new Rect(panel.xMax - sideInset - navWidth, footerY,
                navWidth, footerHeight);
            if (page > 0 && PcButton(previousRect, "上一页", true))
            {
                _host.ChangeFragmentPage(-1, _runtime.Memory);
                HigurashiDiagnosticLog.Info("Fragment",
                    "Changed page=" + _host.FragmentPage + " direction=previous " +
                    RuntimeLocation());
                SuppressInput();
            }
            else if (page == 0)
            {
                DrawDisabledPcButton(previousRect, "上一页", true);
            }

            var centerLeft = previousRect.xMax + sideGap;
            var centerRight = nextRect.xMin - sideGap;
            var centerWidth = Mathf.Max(1f, centerRight - centerLeft);
            var centerGap = Mathf.Min(8f * scale, centerWidth / 12f);
            var centerButtonWidth = Mathf.Max(1f,
                (centerWidth - centerGap * 2f) / 3f);
            var centerGroupWidth = centerButtonWidth * 3f + centerGap * 2f;
            var centerX = centerLeft + (centerWidth - centerGroupWidth) * 0.5f;
            GUI.Label(new Rect(panel.x + panel.width * 0.83f, headingRect.y,
                panel.width * 0.16f, headingRect.height),
                (page + 1).ToString() + " / " + pageCount.ToString(), _panelTitleStyle);
            if (FittedPcButton(new Rect(centerX, footerY,
                    centerButtonWidth, footerHeight), "返回总览", 11))
            {
                ExitFragmentList();
            }
            if (FittedPcButton(new Rect(centerX + centerButtonWidth + centerGap, footerY,
                    centerButtonWidth, footerHeight), "保存与载入", 11))
            {
                AutoSaveFragmentProgress("fragment-list-save-load");
                _saveLoadVisible = true;
                SuppressInput();
            }
            if (FittedPcButton(new Rect(centerX + (centerButtonWidth + centerGap) * 2f, footerY,
                    centerButtonWidth, footerHeight), "返回主菜单", 11))
            {
                HigurashiDiagnosticLog.Info("Fragment",
                    "Returning to title from fragment list page=" + page + " " +
                    RuntimeLocation());
                AutoSaveFragmentProgress("fragment-list-return-title");
                ReturnToTitle(autoSave: false);
            }

            if (page < pageCount - 1 && PcButton(nextRect, "下一页", true))
            {
                _host.ChangeFragmentPage(1, _runtime.Memory);
                HigurashiDiagnosticLog.Info("Fragment",
                    "Changed page=" + _host.FragmentPage + " direction=next " +
                    RuntimeLocation());
                SuppressInput();
            }
            else if (page >= pageCount - 1)
            {
                DrawDisabledPcButton(nextRect, "下一页", true);
            }

            GUI.enabled = previousGuiEnabled;
            if (tutorialPending)
            {
                DrawFragmentTutorialIfNeeded();
            }
            else if (continuationNoticePending)
            {
                DrawFragment51ContinuationNotice();
            }
        }

        private void DrawFragmentEntry(Rect rect, HigurashiFragmentDefinition entry)
        {
            var state = _host.GetFragmentViewState(entry, _runtime.Memory);
            var available = _host.AreFragmentPrerequisitesMet(entry, _runtime.Memory);
            var selected = _host.SelectedFragmentId == entry.Id;
            var border = selected
                ? new Color(0.92f, 0.08f, 0.03f, 1f)
                : FragmentStateColor(state, available);
            FillRect(rect, border);
            var label = entry.Id.ToString("00") + "  " + FragmentStateLabel(state, available) +
                "\n" + (entry.Title ?? string.Empty);
            var face = Inset(rect, Mathf.Max(1f, 2f * UiScale));
            var art = _host.GetFragmentPreview(entry.Id, selected);
            if (art != null)
            {
                GUI.DrawTexture(face, art, ScaleMode.StretchToFill, true);
                var overlay = _host.GetFragmentOverlay(state);
                if (overlay != null) GUI.DrawTexture(face, overlay, ScaleMode.StretchToFill, true);
                var badge = new Rect(face.x, face.y, face.width * 0.57f, face.height * 0.23f);
                FillRect(badge, new Color(0.04f, 0.02f, 0.08f, 0.84f));
                var status = entry.Id.ToString("00") + " " + FragmentStateLabel(state, available);
                GUI.Label(badge, status, FitWrappedLabelStyle(_panelTitleStyle, status, badge, 10));
            }
            // Locked cards stay selectable for prerequisite inspection, never for playback.
            if (art != null ? GUI.Button(rect, GUIContent.none, GUIStyle.none)
                            : FittedPcButton(face, label, 11))
            {
                if (selected && available)
                {
                    StartSelectedFragment();
                }
                else
                {
                    _host.SelectFragment(entry.Id, _runtime.Memory);
                    SuppressInput();
                }
            }
        }

        private void DrawFragmentDetails(Rect rect)
        {
            FillRect(rect, new Color(0.055f, 0.022f, 0.09f, 0.84f));
            var scale = Mathf.Min(UiScale, rect.height / 172f);
            var entry = _host.GetSelectedFragment();
            if (entry == null)
            {
                GUI.Label(Inset(rect, 12f * scale), "轻触上方碎片，查看它的状态和解锁条件。",
                    _panelTitleStyle);
                return;
            }

            var available = _host.AreFragmentPrerequisitesMet(entry, _runtime.Memory);
            var textRect = new Rect(rect.x + 14f * scale, rect.y + 8f * scale,
                rect.width * 0.46f, rect.height * 0.61f);
            var detail = "碎片说明\n" + (entry.Description ?? string.Empty);
            GUI.Label(textRect, detail, FitWrappedLabelStyle(_statusStyle, detail, textRect, 10));
            var requirements = _host.FragmentPrerequisiteSummary(entry, _runtime.Memory);
            var lines = requirements.Split('\n');
            var columns = lines.Length > 4 ? 2 : 1;
            var rows = (lines.Length + columns - 1) / columns;
            var width = rect.width * 0.49f / columns;
            for (var col = 0; col < columns; col++)
            {
                var column = new Rect(rect.center.x + col * width, rect.y + 8f * scale,
                    width, rect.height - 16f * scale);
                var text = (col == 0 ? "前置碎片\n" : "\n") +
                    string.Join("\n", lines, col * rows, Mathf.Min(rows, lines.Length - col * rows));
                GUI.Label(column, text, FitWrappedLabelStyle(_statusStyle, text, column, 10));
            }
            var actionRect = new Rect(textRect.x, rect.yMax - 54f * scale,
                textRect.width, 46f * scale);
            if (available)
            {
                if (PcButton(actionRect, "阅读此碎片", true))
                {
                    StartSelectedFragment();
                }
            }
            else
            {
                DrawDisabledPcButton(actionRect, "未满足前置条件", true);
            }
        }

        private void DrawFragmentTutorialIfNeeded()
        {
            if (PlayerPrefs.GetInt(FragmentTutorialSeenKey, 0) != 0)
            {
                return;
            }

            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.14f, safe.y + safe.height * 0.09f,
                safe.width * 0.72f, safe.height * 0.82f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "碎片操作说明");
            var text =
                "轻触一个碎片\n显示名称、状态与解锁条件。\n\n" +
                "再次轻触该碎片，或按“阅读此碎片”\n进入已经满足条件的内容。\n\n" +
                "灰色/锁定状态表示条件尚未满足；\n" +
                "可用底部“上一页／下一页”浏览全部碎片。";
            GUI.Label(new Rect(panel.x + 42f * scale, panel.y + 84f * scale,
                panel.width - 84f * scale, panel.height - 155f * scale), text, _dialogueStyle);
            if (PcButton(new Rect(panel.center.x - 160f * scale, panel.yMax - 58f * scale,
                    320f * scale, 43f * scale), "我知道了", true))
            {
                PlayerPrefs.SetInt(FragmentTutorialSeenKey, 1);
                PlayerPrefs.Save();
                SuppressInput();
            }
        }

        private void DrawFragment51ContinuationNotice()
        {
            if (!_fragment51ContinuationNoticeVisible)
            {
                return;
            }

            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.14f, safe.y + safe.height * 0.20f,
                safe.width * 0.72f, safe.height * 0.60f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "提示");
            GUI.Label(new Rect(panel.x + 42f * scale, panel.y + 92f * scale,
                panel.width - 84f * scale, panel.height - 185f * scale),
                "请再次阅读‘碎片50 祭囃篇的碎片’，以继续正篇流程。",
                _dialogueStyle);
            if (PcButton(new Rect(panel.center.x - 160f * scale, panel.yMax - 58f * scale,
                    320f * scale, 43f * scale), "我知道了", true))
            {
                _fragment51ContinuationNoticeVisible = false;
                SuppressInput();
            }
        }

        private static string FragmentStateLabel(HigurashiFragmentViewState state, bool available)
        {
            switch (state)
            {
                case HigurashiFragmentViewState.Viewed:
                    return "已读";
                case HigurashiFragmentViewState.BrokenButFixable:
                    return "待重读";
                case HigurashiFragmentViewState.Broken:
                    return "未解锁";
                default:
                    return available ? "可读" : "未解锁";
            }
        }

        private static Color FragmentStateColor(HigurashiFragmentViewState state, bool available)
        {
            switch (state)
            {
                case HigurashiFragmentViewState.Viewed:
                    return new Color(0.26f, 0.52f, 0.31f, 0.98f);
                case HigurashiFragmentViewState.BrokenButFixable:
                    return new Color(0.75f, 0.48f, 0.04f, 0.98f);
                case HigurashiFragmentViewState.Broken:
                    return new Color(0.22f, 0.22f, 0.24f, 0.98f);
                default:
                    return available
                        ? new Color(0.70f, 0.06f, 0.03f, 0.98f)
                        : new Color(0.22f, 0.22f, 0.24f, 0.98f);
            }
        }

        private void DrawMessageWindow()
        {
            var content = GetContentRect();
            content.position += _host.WindowPresentationOffset * (content.height / 480f);
            var scale = UiScale;
            var windowFade = _host.WindowOpacity;
            var toolbarReserve = Mathf.Min(content.width * 0.18f, 250f * scale);
            var dialogueWidth = content.width - 56f * scale - toolbarReserve;
            // CalcHeight 必须与最终填充层使用同一份归一化文本与标签语义。
            var layoutText = NormalizeSizeTagsForDraw(
                _host.Dialogue + (_host.IsDialogueRevealComplete ? "　▼" : string.Empty),
                _dialogueStyle);
            var speakerHeight = string.IsNullOrEmpty(_host.Speaker) ? 0f : 39f * scale;
            var dialogueHeight = _dialogueStyle.CalcHeight(new GUIContent(layoutText), dialogueWidth);
            var minimumHeight = Mathf.Max(content.height * 0.18f, 132f * scale);
            // Long PC text boxes can contain several appended lines. Let the
            // window grow before clipping instead of cutting the last line.
            var maximumHeight = Mathf.Max(minimumHeight, content.height * 0.48f);
            var height = Mathf.Clamp(speakerHeight + dialogueHeight + 26f * scale,
                minimumHeight, maximumHeight);
            var rect = new Rect(content.x, content.yMax - height, content.width, height);
            var opacity = Mathf.Clamp01(_settings.windowOpacity / 100f);
            if (_host.WindowBackgroundTexture != null)
            {
                var previous = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, opacity * windowFade);
                GUI.DrawTexture(rect, _host.WindowBackgroundTexture, ScaleMode.StretchToFill, true);
                GUI.color = previous;
            }
            else
            {
                FillRect(rect, new Color(0.005f, 0.005f, 0.008f,
                    Mathf.Lerp(0.30f, 0.76f, opacity) * windowFade));
            }
            FillRect(new Rect(rect.x, rect.y, rect.width, Mathf.Max(1f, scale)),
                new Color(1f, 1f, 1f, 0.34f * windowFade));

            var left = rect.x + 24f * scale;
            var top = rect.y + 10f * scale;
            var previousGuiColor = GUI.color;
            GUI.color = new Color(previousGuiColor.r, previousGuiColor.g,
                previousGuiColor.b, previousGuiColor.a * windowFade);
            if (!string.IsNullOrEmpty(_host.Speaker))
            {
                DrawDialogueLabel(new Rect(left, top, dialogueWidth, 40f * scale),
                    NormalizeSizeTagsForDraw(_host.Speaker, _speakerStyle), _speakerStyle, true);
                top += 39f * scale;
            }
            var previousDialogueColor = _dialogueStyle.normal.textColor;
            _dialogueStyle.normal.textColor = _host.DialogueColor;
            DrawDialogueLabel(
                new Rect(left, top, dialogueWidth, rect.yMax - top - 14f * scale),
                NormalizeSizeTagsForDraw(
                    _host.VisibleDialogue + (_host.IsDialogueRevealComplete ? "　▼" : string.Empty),
                    _dialogueStyle),
                _dialogueStyle, true);
            _dialogueStyle.normal.textColor = previousDialogueColor;
            GUI.color = previousGuiColor;
        }

        private void DrawCinematicDialogue()
        {
            var content = GetContentRect();
            content.position += _host.WindowPresentationOffset * (content.height / 480f);
            var scale = UiScale;
            var rect = new Rect(content.x + content.width * 0.10f,
                content.y + content.height * 0.72f,
                content.width * 0.80f, content.height * 0.20f);
            var text = NormalizeSizeTagsForDraw(
                _host.VisibleDialogue + (_host.IsDialogueRevealComplete ? "　▼" : string.Empty),
                _dialogueStyle);
            var previousGuiColor = GUI.color;
            var windowFade = _host.WindowOpacity;
            GUI.color = new Color(previousGuiColor.r, previousGuiColor.g,
                previousGuiColor.b, previousGuiColor.a * windowFade);
            var previousDialogueColor = _dialogueStyle.normal.textColor;
            _dialogueStyle.normal.textColor = _host.DialogueColor;
            DrawDialogueLabel(rect, text, _dialogueStyle, true);
            _dialogueStyle.normal.textColor = previousDialogueColor;
            GUI.color = previousGuiColor;
        }

        private void DrawCreditsScreen()
        {
            var content = GetContentRect();
            var scale = UiScale;
            var isEpisodeEight = HigurashiActiveChapter.Profile.EpisodeNumber == 8;
            GUI.color = new Color(0f, 0f, 0f, 0.16f);
            GUI.DrawTexture(content, _solidWhite);
            GUI.color = Color.white;

            if (isEpisodeEight)
            {
                DrawEpisodeEightCredits(content, scale);
                return;
            }

            var left = content.x + 34f * scale;
            var top = content.y + 22f * scale;
            DrawShadowLabel(new Rect(left, top, content.width * 0.52f, 64f * scale),
                "YCX STUDIOS 汉化组", _titleStyle);
            GUI.Label(new Rect(content.xMax - content.width * 0.38f - 30f * scale,
                    content.y + 26f * scale, content.width * 0.38f, 82f * scale),
                "寒蝉鸣泣之时\n" + HigurashiActiveChapter.Profile.ChineseChapterTitle,
                _panelTitleStyle);
            top += 88f * scale;
            var credits = "参与人员\n" +
                "原翻译：mayurina（里娜），srwfe（繁），纯真な工房（简），NNET，雪\n" +
                "原润色：61y，晴，只是路人，Mize\n" +
                "监制：ycx\n技术：ycx\n翻译：ycx\n" +
                "校对＆润色：ycx，ReKo，DoSun，Xuee\n" +
                "美工：ycx\n测试：ycx";
            GUI.Label(new Rect(left, top, content.width * 0.72f, content.height * 0.62f),
                credits, _dialogueStyle);
            DrawShadowLabel(new Rect(content.x, content.yMax - 145f * scale,
                    content.width, 58f * scale),
                "简体中文版汉化补丁 Ver 1.4", _titleStyle);
            GUI.Label(new Rect(content.x, content.yMax - 82f * scale,
                    content.width, 38f * scale),
                "哔哩哔哩专栏　×　其乐 KeyLol　共同发布", _panelTitleStyle);
            GUI.Label(new Rect(content.x, content.yMax - 42f * scale,
                    content.width, 30f * scale),
                "轻触屏幕继续", _statusStyle);
        }

        private void DrawEpisodeEightCredits(Rect content, float scale)
        {
            var marginX = Mathf.Max(18f * scale, content.width * 0.027f);
            var marginY = Mathf.Max(14f * scale, content.height * 0.028f);
            var headingHeight = Mathf.Clamp(content.height * 0.075f,
                38f * scale, 62f * scale);
            var headingStyle = new GUIStyle(_sectionHeaderStyle)
            {
                alignment = TextAnchor.MiddleLeft
            };
            DrawShadowLabel(new Rect(content.x + marginX, content.y + marginY,
                    content.width * 0.48f, headingHeight),
                "参与人员", headingStyle);

            var credits = "翻译：990，麻生早纪\n" +
                          "校对：枝愛\n" +
                          "程序：-饭-，qutezsy001\n" +
                          "润色：990，麻生早纪\n" +
                          "特别鸣谢：蝉吧全体吧友,DS,DB,GPT";
            var bodyRect = new Rect(content.x + marginX,
                content.y + marginY + headingHeight + 4f * scale,
                content.width * 0.64f,
                content.height - marginY * 2f - headingHeight - 4f * scale);
            var bodyStyle = new GUIStyle(_dialogueStyle)
            {
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            var bodyContent = new GUIContent(credits);
            var minimumFontSize = Mathf.Max(16, Mathf.RoundToInt(18f * scale));
            while (bodyStyle.fontSize > minimumFontSize &&
                   bodyStyle.CalcHeight(bodyContent, bodyRect.width) > bodyRect.height)
            {
                bodyStyle.fontSize--;
            }
            DrawShadowLabel(bodyRect, credits, bodyStyle);

            if (_creditsSeriesLogo == null)
            {
                _creditsSeriesLogo = _host.GetInterfaceTexture("logo");
            }
            if (_creditsChapterTitle == null)
            {
                _creditsChapterTitle = _host.GetInterfaceTexture("scenario/title");
            }

            var logoWidth = Mathf.Min(content.width * 0.41f, content.height * 0.77f);
            var logoHeight = logoWidth / 2.9569f;
            var logoRect = new Rect(content.xMax - marginX - logoWidth,
                content.y + marginY, logoWidth, logoHeight);
            // scenario/title 的汉化图字形区为 x 311-866、y 116-256（含副标题全句），
            // 裁切区留 10 px 边并保持旧版"祭囃篇"字高（旧裁切宽 355 对应 0.48）。
            var chapterWidth = logoWidth * 0.48f * 576f / 355f;
            var chapterHeight = chapterWidth * 152f / 576f;
            var chapterRect = new Rect(content.xMax - marginX - chapterWidth,
                logoRect.yMax + 5f * scale, chapterWidth, chapterHeight);

            if (_creditsSeriesLogo != null && _creditsChapterTitle != null)
            {
                DrawTextureRegion(logoRect, _creditsSeriesLogo,
                    new Rect(206f / 1920f, 285f / 1080f, 1508f / 1920f, 510f / 1080f));
                DrawTextureRegion(chapterRect, _creditsChapterTitle,
                    new Rect(300f / 1920f, 818f / 1080f, 576f / 1920f, 152f / 1080f));
            }
            else
            {
                var fallbackRect = new Rect(content.xMax - marginX - content.width * 0.38f,
                    content.y + marginY, content.width * 0.38f, content.height * 0.22f);
                DrawShadowLabel(fallbackRect, "寒蝉鸣泣之时解\n祭囃篇", _panelTitleStyle);
            }
        }

        private static void DrawTextureRegion(Rect destination, Texture texture, Rect source)
        {
            GUI.DrawTextureWithTexCoords(destination, texture, source, true);
        }

        private void DrawTitleScreen()
        {
            var safe = GetGuiSafeArea();
            if (_chapterJumpVisible)
            {
                DrawChapterJumpScreen(safe);
                return;
            }
            if (_extrasVisible)
            {
                DrawExtrasScreen(safe);
                return;
            }
            if (_settingsVisible)
            {
                DrawSettings(safe);
                return;
            }
            if (_saveLoadVisible)
            {
                DrawSaveLoadScreen();
                return;
            }
            if (_helpVisible)
            {
                DrawHelpScreen();
                return;
            }

            var scale = UiScale;
            var width = Mathf.Clamp(safe.width * 0.25f, 300f * scale, 430f * scale);
            var x = safe.center.x - width * 0.5f;
            var buttonHeight = 54f * scale;
            var gap = 10f * scale;
            var buttonCount = IsTipsMenuUnlocked ? 5 : 4;
            var groupHeight = buttonCount * buttonHeight + (buttonCount - 1) * gap;
            var copyrightY = safe.yMax - 43f * scale;
            var portY = copyrightY - 66f * scale;
            var y = Mathf.Min(safe.y + safe.height * 0.52f, portY - groupHeight - 10f * scale);
            var titleReady = _host.IsTitleInputReady;
            if (PcButton(new Rect(x, y, width, buttonHeight), "开始游戏") && titleReady)
            {
                StartGame();
            }
            y += buttonHeight + gap;
            if (PcButton(new Rect(x, y, width, buttonHeight), "继续游戏") && titleReady)
            {
                _saveLoadVisible = true;
                SuppressInput();
            }
            y += buttonHeight + gap;
            if (PcButton(new Rect(x, y, width, buttonHeight), "系统设置") && titleReady)
            {
                _settingsVisible = true;
                SuppressInput();
            }
            y += buttonHeight + gap;
            if (IsTipsMenuUnlocked &&
                PcButton(new Rect(x, y, width, buttonHeight), "追加内容") && titleReady)
            {
                RefreshUnlockProgressFromSaves();
                _extrasVisible = true;
                SuppressInput();
            }
            if (IsTipsMenuUnlocked)
            {
                y += buttonHeight + gap;
            }
            if (PcButton(new Rect(x, y, width, buttonHeight), "操作说明") && titleReady)
            {
                _helpVisible = true;
                SuppressInput();
            }
            DrawOutlinedLabel(new Rect(safe.x, portY, safe.width, 34f * scale),
                "iOS版移植", _portTitleStyle);
            DrawOutlinedLabel(new Rect(safe.x, portY + 31f * scale, safe.width, 27f * scale),
                "贴吧@bugjump bilibili@Hyperion233", _portSubtitleStyle);
            if (GUI.Button(new Rect(safe.x, portY - 4f * scale,
                    safe.width, 66f * scale), GUIContent.none, GUIStyle.none))
            {
                RegisterPortCreditTap();
            }
            GUI.Label(new Rect(safe.x, safe.yMax - 43f * scale, safe.width, 30f * scale),
                "(C) 龙骑士07 / 07th Expansion", _panelTitleStyle);
        }

        private void RegisterPortCreditTap()
        {
            if (Time.unscaledTime > _portCreditTapDeadline)
            {
                _portCreditTapCount = 0;
            }
            _portCreditTapDeadline = Time.unscaledTime + 2.5f;
            _portCreditTapCount++;
            if (_portCreditTapCount < 5)
            {
                SuppressInput();
                return;
            }
            _portCreditTapCount = 0;
            _portCreditTapDeadline = 0f;
            UnlockNextChapterFromPortCredit();
            SuppressInput();
        }

        private void DrawGameplayControls()
        {
            if (!_host.GameplayUiVisible || (!_host.SavingEnabled && !_host.TipReading) ||
                !_host.InterfaceEnabled ||
                IsModalVisible || _host.ChoiceVisible ||
                _host.CreditsVisible || _host.ChapterPreviewVisible || _host.HistoryVisible)
            {
                return;
            }

            var suppressForFastStop = _touchInput != null && _touchInput.SuppressUiForFastStop;
            var safe = GetGuiSafeArea();
            var scale = UiScale;
            var railWidth = 98f * scale;
            var buttonHeight = 44f * scale;
            var x = safe.xMax - railWidth - 12f * scale;
            var y = safe.y + safe.height * 0.52f;
            if (HudButton(new Rect(x, y, railWidth, buttonHeight), _autoMode ? "自动中" : "自动", suppressForFastStop))
            {
                ToggleAutoMode();
                SuppressInput();
            }
            y += buttonHeight + 7f * scale;
            if (HudButton(new Rect(x, y, railWidth, buttonHeight),
                    _fastTraversal.IsActive ? "停止" : "快进", suppressForFastStop))
            {
                if (_fastTraversal.IsActive)
                {
                    _autoPlayback.ToggleHudFastForward(_fastTraversal);
                }
                else if (ScriptInputValidityPolicy.CanStartFastForward(
                             _runtime.CanInput, _runtime.CanSkip, _host.EndrollVisible))
                {
                    if (_autoPlayback.ToggleHudFastForward(_fastTraversal))
                    {
                        _host.StopVoices();
                        _host.HistoryVisible = false;
                        SyncTouchInputTraversalState();
                        if (_touchInput != null)
                        {
                            _touchInput.NotifyExternalFastTraversalStarted();
                        }
                    }
                }
                else
                {
                    HigurashiDiagnosticLog.Info("Input",
                        "Blocked HUD fast-forward canInput=" + _runtime.CanInput +
                        " canSkip=" + _runtime.CanSkip + " " + RuntimeLocation());
                }
                SuppressInput();
            }
            y += buttonHeight + 7f * scale;
            if (HudButton(new Rect(x, y, railWidth, buttonHeight), "记录", suppressForFastStop))
            {
                _autoPlayback.StopAll(_fastTraversal);
                _host.HistoryVisible = !_host.HistoryVisible;
                if (_host.HistoryVisible)
                {
                    _historyAutoScrollPending = true;
                }
                SuppressInput();
            }
            y += buttonHeight + 7f * scale;
            if (HudButton(new Rect(x, y, railWidth, buttonHeight), "菜单", suppressForFastStop))
            {
                _systemMenuVisible = true;
                _autoPlayback.StopFastTraversal(_fastTraversal);
                _autoPlayback.OnOverlayOrPauseSuspended();
                SuppressInput();
            }

            if (_host.SavingEnabled)
            {
                var quickWidth = 150f * scale;
                var quickY = safe.yMax - 43f * scale;
                if (HudButton(new Rect(safe.xMax - quickWidth * 2f - 22f * scale, quickY,
                        quickWidth, 35f * scale), "快速保存", suppressForFastStop))
                {
                    SaveQuickGame();
                    SuppressInput();
                }
                if (HudButton(new Rect(safe.xMax - quickWidth - 12f * scale, quickY,
                        quickWidth, 35f * scale), "快速读取", suppressForFastStop))
                {
                    LoadLatestQuickGame();
                    SuppressInput();
                }
            }
        }

        private bool HudButton(Rect rect, string text, bool suppressForFastStop)
        {
            return PcButton(rect, text, true) && !suppressForFastStop;
        }

        private void DrawSystemMenu()
        {
            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.12f, safe.y + safe.height * 0.08f,
                safe.width * 0.76f, safe.height * 0.84f);
            FillRect(panel, new Color(0.005f, 0.005f, 0.008f, 0.70f));
            var redField = new Rect(panel.x + panel.width * 0.55f, panel.y,
                panel.width * 0.45f, panel.height);
            FillRect(redField, new Color(0.55f, 0.005f, 0.005f, 0.27f));
            FillRect(new Rect(redField.x, redField.y, Mathf.Max(2f, 3f * scale), redField.height),
                new Color(0.92f, 0.02f, 0.01f, 0.44f));
            DrawSectionHeader(panel, "系统菜单");

            var width = Mathf.Min(panel.width * 0.44f, 470f * scale);
            var x = panel.xMax - width - 28f * scale;
            var y = panel.y + 78f * scale;
            var h = 58f * scale;
            if (PcButton(new Rect(x, y, width, h), "保存与载入"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _saveLoadVisible = true;
                SuppressInput();
            }
            y += h + 12f * scale;
            if (PcButton(new Rect(x, y, width, h), "系统设置"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _settingsVisible = true;
                SuppressInput();
            }
            y += h + 12f * scale;
            if (PcButton(new Rect(x, y, width, h), "隐藏文本框"))
            {
                _host.ToggleWindow();
                CloseAllModals();
                SuppressInput();
            }
            y += h + 12f * scale;
            if (_returnTitleSaveFailed)
            {
                // Auto-save failed before leaving: stay in the story and let
                // the player explicitly choose to retry saving or discard.
                var splitGap = 10f * scale;
                var halfWidth = (width - splitGap) * 0.5f;
                if (FittedPcButton(new Rect(x, y, halfWidth, h), "重试保存并返回", 11))
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle(autoSave: true, discardUnsavedProgress: false);
                    SuppressInput();
                }
                if (FittedPcButton(new Rect(x + halfWidth + splitGap, y, halfWidth, h), "放弃进度返回", 11))
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle(autoSave: false, discardUnsavedProgress: true);
                    SuppressInput();
                }
            }
            else if (PcButton(new Rect(x, y, width, h),
                    _returnTitleConfirm ? "再次点击返回主菜单" : "返回到主菜单"))
            {
                if (_returnTitleConfirm)
                {
                    _returnTitleConfirm = false;
                    ReturnToTitle();
                }
                else
                {
                    _returnTitleConfirm = true;
                    ShowToast(ReturnToTitleSavePolicy.ConfirmPrompt(
                        ReturnToTitleSavePolicy.Decide(
                            _settings != null && _settings.autoSave, CanSaveGame())));
                }
                SuppressInput();
            }
            y += h + 12f * scale;
            if (PcButton(new Rect(x, y, width, h), "操作说明"))
            {
                _systemMenuVisible = false;
                _returnTitleConfirm = false;
                _returnTitleSaveFailed = false;
                _helpVisible = true;
                SuppressInput();
            }
            y += h + 12f * scale;
            if (PcButton(new Rect(x, y, width, h), "关闭菜单"))
            {
                CloseAllModals();
                SuppressInput();
            }

            GUI.Label(new Rect(panel.x + 34f * scale, panel.y + 115f * scale,
                    panel.width * 0.43f, panel.height * 0.55f),
                "触控快捷操作\n\n单指轻触／右→左　推进剧情\n单指左→右　回到上一文本框\n上划　查看记录\n下划　隐藏／显示文本框\n三指左→右　快速回退\n三指右→左　快速前进\n快进中任意触摸　停止",
                _dialogueStyle);
        }

        private void DrawSaveLoadScreen()
        {
            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.06f, safe.y + safe.height * 0.04f,
                safe.width * 0.88f, safe.height * 0.92f);
            DrawPanel(panel, new Color(0.09f, 0f, 0f, 0.94f));
            DrawSectionHeader(panel, "保存与载入");

            var margin = 24f * scale;
            var gap = 12f * scale;
            var gridTop = panel.y + 68f * scale;
            var footer = 164f * scale;
            var cellWidth = (panel.width - margin * 2f - gap) * 0.5f;
            var cellHeight = (panel.yMax - footer - gridTop - gap * 4f) / 5f;
            for (var slot = 1; slot <= 10; slot++)
            {
                var column = (slot - 1) % 2;
                var row = (slot - 1) / 2;
                var rect = new Rect(panel.x + margin + column * (cellWidth + gap),
                    gridTop + row * (cellHeight + gap), cellWidth, cellHeight);
                DrawSaveSlot(slot, rect);
            }

            DrawSpecialSaveRow(panel, panel.yMax - 146f * scale, "快速存档", 101);
            DrawSpecialSaveRow(panel, panel.yMax - 100f * scale, "自动存档", 201);

            if (PcButton(new Rect(panel.center.x - 145f * scale, panel.yMax - 48f * scale,
                    290f * scale, 38f * scale), "关闭", true))
            {
                CloseAllModals();
                SuppressInput();
            }
        }

        private void DrawSpecialSaveRow(Rect panel, float y, string label, int firstSlot)
        {
            var scale = UiScale;
            var margin = 24f * scale;
            var labelWidth = 145f * scale;
            var gap = 10f * scale;
            GUI.Label(new Rect(panel.x + margin, y, labelWidth, 38f * scale), label, _speakerStyle);
            var x = panel.x + margin + labelWidth;
            var width = (panel.width - margin * 2f - labelWidth - gap * 2f) / 3f;
            for (var index = 0; index < 3; index++)
            {
                var slot = firstSlot + index;
                var info = ReadSaveSlotInfo(slot);
                var text = (index + 1).ToString("00", CultureInfo.InvariantCulture) + "　" +
                           (info == null ? "— 无存档 —" : info.Timestamp.ToString("MM-dd HH:mm"));
                using (new GuiEnabledScope(info != null))
                {
                    if (PcButton(new Rect(x + index * (width + gap), y, width, 38f * scale),
                            text, true))
                    {
                        LoadGame(slot);
                        SuppressInput();
                    }
                }
            }
        }

        private void DrawSaveSlot(int slot, Rect rect)
        {
            var scale = UiScale;
            GUI.Box(rect, GUIContent.none, _slotStyle);
            var info = ReadSaveSlotInfo(slot);
            var canSave = CanSaveGame() && slot != LatestSaveSlot;
            var buttonWidth = 82f * scale;
            var buttonGap = 6f * scale;
            var buttonCount = info == null ? (canSave ? 1 : 0) : (canSave ? 3 : 2);
            var controlsWidth = buttonCount <= 0
                ? 0f
                : buttonCount * buttonWidth + (buttonCount - 1) * buttonGap;
            var textX = rect.x + 14f * scale;
            var textWidth = rect.width - 28f * scale - controlsWidth;
            GUI.Label(new Rect(textX, rect.y + 7f * scale, textWidth, 29f * scale),
                slot == LatestSaveSlot
                    ? "最新保存"
                    : "文件 " + (slot - 1).ToString("00", CultureInfo.InvariantCulture),
                _speakerStyle);
            GUI.Label(new Rect(textX, rect.y + 29f * scale, textWidth, rect.height - 31f * scale),
                info == null
                    ? "— 空存档 —"
                    : info.Timestamp.ToString("MM-dd HH:mm") + "  " +
                      (IsKnownLegacyTipsBrowserSave(info) ||
                       IsKnownInvalidControlFlowSave(info)
                          ? "检测到异常流程存档，载入时自动恢复"
                          : info.Summary),
                _saveSummaryStyle);

            var buttonX = rect.xMax - controlsWidth - 10f * scale;
            if (canSave && PcButton(new Rect(buttonX, rect.center.y - 19f * scale,
                    buttonWidth, 38f * scale), info == null ? "保存" : "覆盖", true))
            {
                SaveGame(slot);
                SuppressInput();
            }
            if (canSave)
            {
                buttonX += buttonWidth + buttonGap;
            }
            if (info != null && PcButton(new Rect(buttonX, rect.center.y - 19f * scale,
                    buttonWidth, 38f * scale), "载入", true))
            {
                LoadGame(slot);
                SuppressInput();
            }
            if (info != null)
            {
                buttonX += buttonWidth + buttonGap;
            }
            if (info != null && PcButton(new Rect(buttonX, rect.center.y - 19f * scale,
                    buttonWidth, 38f * scale),
                    _deleteConfirmSlot == slot ? "确认" : "删除", true))
            {
                if (_deleteConfirmSlot == slot)
                {
                    try
                    {
                        DeleteSaveSlot(slot);
                        HigurashiDiagnosticLog.Info("Save",
                            "Deleted slot=" + slot + " kind=" + SaveKind(slot));
                        ShowToast(slot == LatestSaveSlot
                            ? "已删除最新保存"
                            : "已删除文件 " + (slot - 1).ToString("00", CultureInfo.InvariantCulture));
                    }
                    catch (Exception exception)
                    {
                        Debug.LogWarning("Unable to delete save: " + exception.Message);
                        HigurashiDiagnosticLog.Warning("Save",
                            "Delete failed slot=" + slot + " " + exception.Message);
                        ShowToast("删除失败");
                    }
                    _deleteConfirmSlot = -1;
                }
                else
                {
                    _deleteConfirmSlot = slot;
                }
                SuppressInput();
            }
        }

        private void DrawSettings(Rect safe)
        {
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.12f, safe.y + safe.height * 0.06f,
                safe.width * 0.76f, safe.height * 0.88f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "系统设置");

            var innerX = panel.x + 34f * scale;
            var innerWidth = panel.width - 68f * scale;
            var columnGap = 24f * scale;
            var width = (innerWidth - columnGap) * 0.5f;
            var buttonHeight = Mathf.Max(44f, 45f * scale);
            var contentTop = panel.y + 76f * scale;
            var contentBottom = panel.yMax - 66f * scale;
            var viewport = new Rect(innerX, contentTop, innerWidth,
                Mathf.Max(80f * scale, contentBottom - contentTop));
            var leftButtonCount = 7 + (SupportsChapterChoiceMode() ? 1 : 0);
            var leftContentHeight = leftButtonCount * buttonHeight +
                                    Mathf.Max(0, leftButtonCount - 1) * 9f * scale;
            var rightContentHeight = 6f * 66f * scale;
            var contentHeight = Mathf.Max(viewport.height,
                Mathf.Max(leftContentHeight, rightContentHeight) + 8f * scale);
            var content = new Rect(0f, 0f,
                Mathf.Max(1f, viewport.width - 18f * scale), contentHeight);
            _settingsScroll = GUI.BeginScrollView(viewport, _settingsScroll, content);

            var x = 0f;
            var y = 0f;
            var preset = VisualStylePolicy.PresetFor(
                _settings.spriteStyleIndex, _settings.backgroundStyleIndex);
            var presetName = preset < 0
                ? "自定义"
                : MobileOptionDisplayName.ArtSet(
                    preset == VisualStylePolicy.ConsolePreset ? "Console" :
                    preset == VisualStylePolicy.RemakePreset ? "Remake" : "Original");
            if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                    "风格预设：" + presetName, 13))
            {
                var nextPreset = preset < 0 ? VisualStylePolicy.ConsolePreset :
                    (preset + 1) % 3;
                VisualStylePolicy.ApplyPreset(_settings, nextPreset);
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;

            var spriteName = _host.SpriteSets.Count == 0
                ? "主机版"
                : MobileOptionDisplayName.ArtSet(_host.SpriteSets[
                    Mathf.Clamp(_settings.spriteStyleIndex, 0, _host.SpriteSets.Count - 1)]
                    .DisplayName);
            if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                    "立绘风格：" + spriteName, 13,
                    "立绘风格\n" + spriteName))
            {
                _settings.spriteStyleIndex = Next(_settings.spriteStyleIndex,
                    _host.SpriteSets.Count);
                _settings.artSetIndex = _settings.spriteStyleIndex;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;

            var backgroundName = _settings.backgroundStyleIndex == 0
                ? "主机版/重制版背景"
                : "原版背景";
            if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                    "背景风格：" + backgroundName, 13,
                    "背景风格\n" + backgroundName))
            {
                _settings.backgroundStyleIndex = (_settings.backgroundStyleIndex + 1) % 2;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;

            var audioName = _host.AudioSets.Count == 0
                ? "脚本默认"
                : MobileOptionDisplayName.AudioSet(
                    _host.AudioSets[Mathf.Clamp(_settings.audioPresetIndex, 0,
                        _host.AudioSets.Count - 1)].DisplayName);
            if (FittedPcButton(new Rect(x, y, width, buttonHeight), "BGM / SE：" + audioName, 11,
                    "BGM / SE\n" + audioName))
            {
                _settings.audioPresetIndex = Next(_settings.audioPresetIndex, _host.AudioSets.Count);
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;
            if (SupportsChapterChoiceMode())
            {
                if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                        "分支选项：" + ChoiceModeName(_settings.choiceMode), 13))
                {
                    _settings.choiceMode = NextChoiceMode(_settings.choiceMode);
                    _host.ApplySettings(_runtime.Memory);
                    SaveSettings();
                }
                y += buttonHeight + 9f * scale;
            }
            if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                    "口型同步（仅主机版立绘）：" + (_settings.lipSync ? "开" : "关"), 13))
            {
                _settings.lipSync = !_settings.lipSync;
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;
            if (FittedPcButton(new Rect(x, y, width, buttonHeight),
                    "自动保存：" + (_settings.autoSave ? "开" : "关"), 13))
            {
                _settings.autoSave = !_settings.autoSave;
                SaveSettings();
            }
            y += buttonHeight + 9f * scale;
            if (FittedPcButton(new Rect(x, y, width, buttonHeight), "导出系统日志", 13))
            {
                ExportDiagnosticLog();
                SuppressInput();
            }

            x = width + columnGap;
            y = 0f;
            var previousBgmVolume = _settings.bgmVolume;
            DrawSliderRow(x, ref y, width, "背景音乐音量", ref _settings.bgmVolume, 0, 100);
            if (_settings.bgmVolume != previousBgmVolume)
            {
                _host.ApplyAudioSettings();
            }
            DrawSliderRow(x, ref y, width, "语音音量", ref _settings.voiceVolume, 0, 100);
            DrawSliderRow(x, ref y, width, "文本框透明度", ref _settings.windowOpacity, 0, 100);
            DrawSliderRow(x, ref y, width, "文字大小", ref _settings.textScale, 80, 150);
            DrawSliderRow(x, ref y, width, "文本速度", ref _settings.textSpeed, 0, 100);
            DrawSliderRow(x, ref y, width, "自动播放速度", ref _settings.autoSpeed, 0, 100);

            GUI.EndScrollView();

            if (PcButton(new Rect(innerX, panel.yMax - 56f * scale,
                    innerWidth, 43f * scale), "保存并返回", true))
            {
                _host.ApplySettings(_runtime.Memory);
                SaveSettings();
                _settingsVisible = false;
                _styledForHeight = 0f;
                SuppressInput();
            }
        }

        private void DrawSliderRow(float x, ref float y, float width, string label,
            ref int value, int minimum, int maximum)
        {
            var scale = UiScale;
            GUI.Label(new Rect(x, y, width, 28f * scale), label + " " + value + "%", _statusStyle);
            y += 28f * scale;
            var sliderRect = new Rect(x, y, width, 26f * scale);
            var trackRect = new Rect(x, y + 8f * scale, width, 10f * scale);
            GUI.DrawTexture(trackRect, _sliderTrack, ScaleMode.StretchToFill, true);
            var normalized = Mathf.InverseLerp(minimum, maximum, value);
            GUI.DrawTexture(new Rect(trackRect.x, trackRect.y, trackRect.width * normalized,
                trackRect.height), _sliderFill, ScaleMode.StretchToFill, true);
            value = Mathf.RoundToInt(GUI.HorizontalSlider(sliderRect,
                value, minimum, maximum, _sliderStyle, _sliderThumbStyle));
            y += 38f * scale;
        }

        private void DrawHelpScreen()
        {
            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var panel = new Rect(safe.x + safe.width * 0.14f, safe.y + safe.height * 0.09f,
                safe.width * 0.72f, safe.height * 0.82f);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "操作说明");
            var text =
                "单指轻触／右→左　推进剧情\n" +
                "单指左→右　回到上一完整文本框，并恢复画面与声音\n" +
                "单指上划　打开剧情记录\n" +
                "单指下划　隐藏或显示文本框\n" +
                "三指左→右　逐句快速回退\n" +
                "三指右→左　逐句快速前进\n" +
                "快速前进／回退中任意触摸　立即停止";
            GUI.Label(new Rect(panel.x + 42f * scale, panel.y + 84f * scale,
                panel.width - 84f * scale, panel.height - 155f * scale), text, _dialogueStyle);
            if (PcButton(new Rect(panel.center.x - 160f * scale, panel.yMax - 58f * scale,
                    320f * scale, 43f * scale), "我知道了", true))
            {
                PlayerPrefs.SetInt(HelpSeenKey, 1);
                PlayerPrefs.Save();
                _helpVisible = false;
                SuppressInput();
            }
        }

        private void DrawChoices()
        {
            if (TryDrawConsoleChoiceOverlay())
            {
                return;
            }
            if (TryDrawScriptedChoiceOverlay())
            {
                return;
            }

            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var width = Mathf.Min(820f * scale, safe.width - 80f * scale);
            var x = safe.x + (safe.width - width) * 0.5f;
            var height = Mathf.Max(64f * scale, 56f * scale);
            var choiceStyle = new GUIStyle(_pcButtonStyle)
            {
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(Mathf.RoundToInt(18f * scale),
                    Mathf.RoundToInt(18f * scale), Mathf.RoundToInt(8f * scale),
                    Mathf.RoundToInt(8f * scale))
            };
            var choiceHeights = new float[_host.Choices.Count];
            var totalChoicesHeight = 0f;
            for (var i = 0; i < _host.Choices.Count; i++)
            {
                var measured = choiceStyle.CalcHeight(new GUIContent(_host.Choices[i]), width);
                choiceHeights[i] = Mathf.Max(height, measured + 12f * scale);
                totalChoicesHeight += choiceHeights[i];
            }
            var totalHeight = totalChoicesHeight + Mathf.Max(0, _host.Choices.Count - 1) * 10f * scale;
            var verticalMargin = 12f * scale;
            var maxPromptHeight = Mathf.Max(48f * scale,
                safe.height - totalHeight - verticalMargin * 2f);
            var desiredPromptHeight = Mathf.Max(96f * scale,
                _panelTitleStyle.CalcHeight(new GUIContent(_host.Dialogue), width));
            var promptHeight = Mathf.Min(desiredPromptHeight, maxPromptHeight);
            var y = Mathf.Max(safe.y + verticalMargin,
                safe.y + (safe.height - totalHeight - promptHeight) * 0.5f);
            var promptRect = new Rect(x, y, width, promptHeight);
            GUI.Label(promptRect, _host.Dialogue,
                FitWrappedLabelStyle(_panelTitleStyle, _host.Dialogue, promptRect, 16));
            y += promptHeight;
            for (var i = 0; i < _host.Choices.Count; i++)
            {
                var choiceRect = new Rect(x, y, width, choiceHeights[i]);
                if (GUI.Button(choiceRect, _host.Choices[i], choiceStyle))
                {
                    SelectChoice(i);
                    return;
                }
                y += choiceHeights[i] + 10f * scale;
            }
        }

        private bool TryDrawConsoleChoiceOverlay()
        {
            if (!_host.IsConsoleChoiceMenu)
            {
                return false;
            }

            PresentationLayer layer = null;
            foreach (var pair in _host.Layers)
            {
                var candidate = pair.Value;
                if (candidate.Texture == null || string.IsNullOrEmpty(candidate.TextureName) ||
                    !candidate.TextureName.StartsWith("3choices", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                layer = candidate;
                break;
            }
            if (layer == null)
            {
                return false;
            }

            var content = GetPresentationContentRect();
            var layerRect = GetPresentationLayerRect(content, layer);
            if (layerRect.width <= 0f || layerRect.height <= 0f)
            {
                return false;
            }

            var normalizedBands = new[]
            {
                new Rect(351f / 1920f, 320f / 1080f, 1201f / 1920f, 71f / 1080f),
                new Rect(351f / 1920f, 427f / 1080f, 1201f / 1920f, 71f / 1080f),
                new Rect(351f / 1920f, 534f / 1080f, 1201f / 1920f, 71f / 1080f)
            };
            var textScale = Mathf.Clamp(_settings != null ? _settings.textScale : 100, 80, 150) / 100f;
            var labelStyle = new GUIStyle(_pcButtonStyle)
            {
                normal = { background = _transparent },
                hover = { background = _transparent },
                active = { background = _transparent },
                focused = { background = _transparent },
                wordWrap = true,
                clipping = TextClipping.Clip,
                fontSize = Mathf.RoundToInt(Mathf.Clamp(content.height * 0.030f * textScale, 18f, 48f)),
                padding = new RectOffset(6, 6, 2, 2)
            };
            var maxNonOverlappingPadding = Mathf.Max(0f,
                (normalizedBands[1].y - normalizedBands[0].yMax) * layerRect.height * 0.5f - 1f);
            var hitPadding = Mathf.Min(
                Mathf.Max(14f, content.height / 480f * 16f),
                maxNonOverlappingPadding);
            for (var i = 0; i < normalizedBands.Length; i++)
            {
                var band = normalizedBands[i];
                var visible = new Rect(
                    layerRect.x + layerRect.width * band.x,
                    layerRect.y + layerRect.height * band.y,
                    layerRect.width * band.width,
                    layerRect.height * band.height);
                visible = ClipRect(visible, content);
                if (visible.width <= 0f || visible.height <= 0f)
                {
                    continue;
                }

                var hit = ClipRect(new Rect(visible.x, visible.y - hitPadding,
                    visible.width, visible.height + hitPadding * 2f), content);
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    SelectChoice(i);
                    return true;
                }
                DrawShadowLabel(visible, _host.Choices[i], labelStyle);
            }
            return true;
        }

        private bool TryDrawScriptedChoiceOverlay()
        {
            if (_host.Choices.Count != 2 || _host.IsOpeningChoice)
            {
                return false;
            }

            PresentationLayer layer = null;
            foreach (var pair in _host.Layers)
            {
                var candidate = pair.Value;
                if (candidate.Texture == null || string.IsNullOrEmpty(candidate.TextureName) ||
                    !candidate.TextureName.StartsWith("2choices", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                layer = candidate;
                break;
            }
            if (layer == null)
            {
                return false;
            }

            var content = GetPresentationContentRect();
            var layerRect = GetPresentationLayerRect(content, layer);
            if (layerRect.width <= 0f || layerRect.height <= 0f)
            {
                return false;
            }

            // These are the two selectable bands embedded in the original 1920x1080
            // 2choices artwork. Keep the mobile labels in the same artwork space.
            var normalizedBands = new[]
            {
                new Rect(351f / 1920f, 357f / 1080f, 1201f / 1920f, 71f / 1080f),
                new Rect(351f / 1920f, 464f / 1080f, 1201f / 1920f, 71f / 1080f)
            };
            var textScale = Mathf.Clamp(_settings != null ? _settings.textScale : 100, 80, 150) / 100f;
            var labelStyle = new GUIStyle(_pcButtonStyle)
            {
                normal = { background = _transparent },
                hover = { background = _transparent },
                active = { background = _transparent },
                focused = { background = _transparent },
                wordWrap = true,
                clipping = TextClipping.Clip,
                fontSize = Mathf.RoundToInt(Mathf.Clamp(content.height * 0.034f * textScale, 20f, 52f)),
                padding = new RectOffset(6, 6, 2, 2)
            };
            var maxNonOverlappingPadding = Mathf.Max(0f,
                (normalizedBands[1].y - normalizedBands[0].yMax) * layerRect.height * 0.5f - 1f);
            var hitPadding = Mathf.Min(
                Mathf.Max(12f, content.height / 480f * 14f),
                maxNonOverlappingPadding);
            for (var i = 0; i < normalizedBands.Length; i++)
            {
                var band = normalizedBands[i];
                var visible = new Rect(
                    layerRect.x + layerRect.width * band.x,
                    layerRect.y + layerRect.height * band.y,
                    layerRect.width * band.width,
                    layerRect.height * band.height);
                visible = ClipRect(visible, content);
                if (visible.width <= 0f || visible.height <= 0f)
                {
                    continue;
                }

                var hit = ClipRect(new Rect(visible.x, visible.y - hitPadding,
                    visible.width, visible.height + hitPadding * 2f), content);
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    SelectChoice(i);
                    return true;
                }
                DrawShadowLabel(visible, _host.Choices[i], labelStyle);
            }
            return true;
        }

        private static Rect GetPresentationLayerRect(Rect content, PresentationLayer layer)
        {
            layer.GetRenderState(out var layerX, out var layerY, out var layerZ, out _);
            var canonicalHeight = layer.OverrideHeight > 0
                ? layer.OverrideHeight
                : Mathf.Min(layer.Texture.height, 480f);
            var canonicalWidth = layer.OverrideWidth > 0
                ? layer.OverrideWidth
                : layer.Texture.width * canonicalHeight / layer.Texture.height;
            var screenScale = content.height / 480f;
            var depthScale = Mathf.Max(0.05f, 1f - layerZ / 400f);
            var width = canonicalWidth * screenScale * depthScale;
            var height = canonicalHeight * screenScale * depthScale;
            var x = layer.IsCentered
                ? content.center.x + layerX * screenScale - width * 0.5f
                : content.center.x + layerX * screenScale;
            var y = layer.IsCentered
                ? content.center.y + layerY * screenScale - height * 0.5f
                : content.center.y + layerY * screenScale;
            return new Rect(x, y, width, height);
        }

        private static Rect ClipRect(Rect rect, Rect bounds)
        {
            var xMin = Mathf.Max(rect.xMin, bounds.xMin);
            var yMin = Mathf.Max(rect.yMin, bounds.yMin);
            var xMax = Mathf.Min(rect.xMax, bounds.xMax);
            var yMax = Mathf.Min(rect.yMax, bounds.yMax);
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private void DrawHistory()
        {
            var scale = UiScale;
            var safe = GetGuiSafeArea();
            FillRect(safe, new Color(0f, 0f, 0f, 0.20f));
            DrawSectionHeader(safe, "剧情记录");

            // Keep the PC layout's scenery visible through a dark, centered reading panel.
            var panel = new Rect(safe.x + safe.width * 0.095f, safe.y + 68f * scale,
                safe.width * 0.81f, safe.height - 88f * scale);
            FillRect(panel, new Color(0.035f, 0.055f, 0.060f, 0.66f));
            var closeWidth = Mathf.Min(190f * scale, panel.width * 0.18f);
            var closeHeight = 43f * scale;
            var closeRect = new Rect(panel.xMax - closeWidth - 18f * scale,
                panel.yMax - closeHeight - 16f * scale, closeWidth, closeHeight);
            var viewport = new Rect(panel.x + 25f * scale, panel.y + 20f * scale,
                panel.width - 50f * scale, panel.height - closeHeight - 50f * scale);
            var contentWidth = viewport.width - 26f * scale;
            var entryWidth = contentWidth - 20f * scale;
            var contentHeight = 16f * scale;
            for (var i = 0; i < _host.History.Count; i++)
            {
                var entryText = NormalizeSizeTagsForDraw(_host.History[i], _historyStyle);
                contentHeight += Mathf.Max(36f * scale,
                    _historyStyle.CalcHeight(new GUIContent(entryText), entryWidth)) + 12f * scale;
            }
            contentHeight = Mathf.Max(viewport.height, contentHeight);
            var maxScroll = Mathf.Max(0f, contentHeight - viewport.height);
            if (_historyAutoScrollPending)
            {
                _historyScroll.y = maxScroll;
                _historyAutoScrollPending = false;
            }
            _historyScroll.y = Mathf.Clamp(_historyScroll.y, 0f, maxScroll);
            _historyScroll = GUI.BeginScrollView(
                viewport,
                _historyScroll,
                new Rect(0, 0, contentWidth, contentHeight));
            var y = 8f * scale;
            for (var i = 0; i < _host.History.Count; i++)
            {
                var entryText = NormalizeSizeTagsForDraw(_host.History[i], _historyStyle);
                var entryHeight = Mathf.Max(36f * scale,
                    _historyStyle.CalcHeight(new GUIContent(entryText), entryWidth));
                var entryRect = new Rect(10f * scale, y, entryWidth, entryHeight);
                if (GUI.Button(entryRect, GUIContent.none, GUIStyle.none) &&
                    _host.ReplayHistoryVoice(i))
                {
                    ShowToast("正在重播该句语音");
                }
                GUI.Label(entryRect, entryText, _historyStyle);
                y += entryHeight + 12f * scale;
            }
            GUI.EndScrollView();
            if (PcButton(closeRect, "关闭", true))
            {
                _host.HistoryVisible = false;
                _historyAutoScrollPending = false;
                SuppressInput();
            }
        }

        private void DrawBadEndingDecision()
        {
            var safe = GetGuiSafeArea();
            DrawModalShade(safe);
            var scale = UiScale;
            var width = Mathf.Min(760f * scale, safe.width - 64f * scale);
            var height = Mathf.Min(360f * scale, safe.height - 54f * scale);
            var panel = new Rect(safe.center.x - width * 0.5f,
                safe.center.y - height * 0.5f, width, height);
            DrawPcModalPanel(panel);
            DrawSectionHeader(panel, "坏结局");

            var messageRect = new Rect(panel.x + 38f * scale, panel.y + 82f * scale,
                panel.width - 76f * scale, 92f * scale);
            GUI.Label(messageRect,
                "本路线已结束。可以返回刚才的剧情选项重新选择，或返回主菜单。",
                FitWrappedLabelStyle(_dialogueStyle,
                    "本路线已结束。可以返回刚才的剧情选项重新选择，或返回主菜单。",
                    messageRect, 16));

            var gap = 18f * scale;
            var buttonWidth = (panel.width - 76f * scale - gap) * 0.5f;
            var buttonY = panel.yMax - 72f * scale;
            if (PcButton(new Rect(panel.x + 38f * scale, buttonY,
                    buttonWidth, 46f * scale), "回到选项", true))
            {
                ReturnToStoryChoice();
            }
            if (PcButton(new Rect(panel.x + 38f * scale + buttonWidth + gap,
                    buttonY, buttonWidth, 46f * scale), "返回主菜单", true))
            {
                AcceptBadEndingAndReturnToTitle();
            }
        }

        private void DrawImportScreen()
        {
            var safe = GetGuiSafeArea();
            var scale = UiScale;
            var panelWidth = Mathf.Min(1096f * scale, safe.width - 48f * scale);
            var panelTop = safe.y + safe.height * 0.15f;
            var availableHeight = Mathf.Max(1f, safe.yMax - panelTop - 8f * scale);
            var panelHeight = Mathf.Min(520f * scale, availableHeight);
            panelHeight = Mathf.Max(panelHeight, Mathf.Min(280f, availableHeight));
            var panel = new Rect(safe.center.x - panelWidth * 0.5f,
                panelTop, panelWidth, panelHeight);

            var titleHeight = Mathf.Max(38f, 52f * scale);
            GUI.Label(new Rect(panel.x, Mathf.Max(safe.y, panel.y - titleHeight - 10f * scale),
                    panel.width, titleHeight),
                HigurashiActiveChapter.Profile.FullChineseTitle + "　 iOS 移植版",
                _importTitleStyle);

            DrawPcModalPanel(panel);
            var paddingX = Mathf.Max(22f * scale, panel.width * 0.055f);
            var header = new Rect(panel.x + 24f * scale, panel.y + panel.height * 0.035f,
                Mathf.Min(430f * scale, panel.width * 0.48f),
                Mathf.Clamp(panel.height * 0.085f, 30f, 42f * scale));
            GUI.DrawTexture(header, _sectionHeader, ScaleMode.StretchToFill, true);
            GUI.Label(new Rect(header.x + 16f * scale, header.y,
                    header.width - 24f * scale, header.height),
                "数据包导入", _sectionHeaderStyle);

            var packNameWidth = Mathf.Max(1f, panel.xMax - paddingX - header.xMax - 18f * scale);
            GUI.Label(new Rect(header.xMax + 18f * scale, header.y,
                    packNameWidth, header.height),
                HigurashiActiveChapter.Profile.DataPackFileName, _importDetailRightStyle);

            var initStatusVisible = _startupLifecycle.IsInitializationStatusVisible;
            var status = initStatusVisible ? _runtimeStatus : _dataPack.Status;
            var progress = initStatusVisible ? 1f : Mathf.Clamp01(_dataPack.Progress);
            var stage = ImportStage(status, progress, _dataPack.IsRunning, initStatusVisible);
            DrawImportSteps(new Rect(panel.x + paddingX, panel.y + panel.height * 0.19f,
                panel.width - paddingX * 2f, panel.height * 0.20f), stage, scale);

            var body = new Rect(panel.x + paddingX, panel.y + panel.height * 0.49f,
                panel.width - paddingX * 2f, panel.height * 0.29f);
            var failed = IsImportFailure(status) ||
                         (initStatusVisible &&
                          (ContainsImportText(status, "failed") ||
                           ContainsImportText(status, "fault")));
            var headline = ImportHeadline(status, _dataPack.IsRunning, initStatusVisible);
            var percentWidth = Mathf.Clamp(body.width * 0.16f, 76f * scale, 150f * scale);
            var statusHeight = Mathf.Max(34f, body.height * 0.31f);
            var statusStyle = failed ? new GUIStyle(_importStatusStyle) : _importStatusStyle;
            if (failed)
            {
                statusStyle.normal.textColor = new Color(1f, 0.32f, 0.27f);
            }
            GUI.Label(new Rect(body.x, body.y, body.width - percentWidth - 12f * scale,
                    statusHeight), headline, statusStyle);

            if (_dataPack.IsRunning || progress > 0f || initStatusVisible)
            {
                GUI.Label(new Rect(body.xMax - percentWidth, body.y,
                        percentWidth, statusHeight),
                    Mathf.RoundToInt(progress * 100f) + "%", _importPercentStyle);
                var track = new Rect(body.x, body.y + statusHeight + 8f * scale,
                    body.width, Mathf.Max(18f, 22f * scale));
                DrawImportProgressBar(track, progress, scale);

                var detailY = track.yMax + 11f * scale;
                var currentFile = _dataPack.CurrentFile;
                var detail = failed ? status : currentFile;
                GUI.Label(new Rect(body.x, detailY, body.width * 0.68f, 26f * scale),
                    detail, _importDetailStyle);
                var count = _dataPack.TotalFiles > 0
                    ? _dataPack.CurrentFileIndex.ToString("N0") + " / " +
                      _dataPack.TotalFiles.ToString("N0") + " 个文件"
                    : string.Empty;
                GUI.Label(new Rect(body.x + body.width * 0.68f, detailY,
                        body.width * 0.32f, 26f * scale),
                    count, _importDetailRightStyle);
            }
            else if (!initStatusVisible && !failed)
            {
                var buttonWidth = Mathf.Clamp(body.width * 0.46f, 260f * scale, 520f * scale);
                var buttonHeight = Mathf.Max(44f, 54f * scale);
                if (PcButton(new Rect(body.center.x - buttonWidth * 0.5f,
                        body.y + statusHeight + 10f * scale, buttonWidth, buttonHeight),
                        "请选择数据包"))
                {
                    BeginDataPackSelection();
                }
            }

            var footerY = panel.y + panel.height * 0.82f;
            var footerHeight = panel.yMax - footerY;
            FillRect(new Rect(panel.x + paddingX, footerY,
                panel.width - paddingX * 2f, Mathf.Max(1f, 1f * scale)),
                new Color(0.30f, 0.30f, 0.32f, 0.82f));
            var footerText = failed ? status : ImportSecurityStatus(stage);
            FillRect(new Rect(panel.x + paddingX, footerY + footerHeight * 0.5f - 3f * scale,
                Mathf.Max(6f, 7f * scale), Mathf.Max(6f, 7f * scale)),
                failed ? new Color(0.65f, 0.05f, 0.03f) : new Color(0.78f, 0.02f, 0.015f));
            GUI.Label(new Rect(panel.x + paddingX + 16f * scale, footerY + 7f * scale,
                    panel.width * 0.57f, Mathf.Max(1f, footerHeight - 10f * scale)),
                footerText, _importDetailStyle);
            if (failed && !_dataPack.IsRunning)
            {
                var retryWidth = Mathf.Clamp(panel.width * 0.27f, 150f * scale, 260f * scale);
                var retryHeight = Mathf.Max(44f, 44f * scale);
                if (PcButton(new Rect(panel.xMax - paddingX - retryWidth,
                        footerY + 3f * scale, retryWidth, retryHeight),
                        "重新选择数据包", true))
                {
                    BeginDataPackSelection();
                }
            }
            else
            {
                GUI.Label(new Rect(panel.x + panel.width * 0.61f, footerY + 7f * scale,
                        panel.width - paddingX - panel.width * 0.61f,
                        Mathf.Max(1f, footerHeight - 10f * scale)),
                    "完成后将自动进入 OP 动画设置", _importDetailRightStyle);
            }
        }

        private void DrawImportSteps(Rect area, int activeStage, float scale)
        {
            var labels = new[] { "选择文件", "验证数据包", "解压与校验", "准备启动" };
            var markerSize = Mathf.Clamp(area.height * 0.52f, 30f, 42f * scale);
            var lineY = area.y + markerSize * 0.5f;
            var firstX = area.x + area.width * 0.125f;
            var lastX = area.x + area.width * 0.875f;
            FillRect(new Rect(firstX, lineY, lastX - firstX, Mathf.Max(1f, scale)),
                new Color(0.38f, 0.38f, 0.40f, 0.9f));
            if (activeStage > 0)
            {
                var redWidth = (lastX - firstX) * Mathf.Clamp01(activeStage / 3f);
                FillRect(new Rect(firstX, lineY, redWidth, Mathf.Max(1f, scale)),
                    new Color(0.72f, 0.02f, 0.015f, 0.95f));
            }

            for (var i = 0; i < labels.Length; i++)
            {
                var centerX = area.x + area.width * ((i + 0.5f) / labels.Length);
                var marker = new Rect(centerX - markerSize * 0.5f, area.y,
                    markerSize, markerSize);
                var completed = i < activeStage;
                var active = i == activeStage;
                FillRect(marker, active
                    ? new Color(0.93f, 0.025f, 0.015f, 1f)
                    : completed
                        ? new Color(0.48f, 0.005f, 0.005f, 1f)
                        : new Color(0.025f, 0.025f, 0.03f, 1f));
                var border = Mathf.Max(1f, active ? 2f * scale : scale);
                FillRect(new Rect(marker.x, marker.y, marker.width, border),
                    active ? new Color(1f, 0.32f, 0.28f) : new Color(0.52f, 0.52f, 0.55f));
                FillRect(new Rect(marker.x, marker.yMax - border, marker.width, border),
                    active ? new Color(1f, 0.32f, 0.28f) : new Color(0.52f, 0.52f, 0.55f));
                FillRect(new Rect(marker.x, marker.y, border, marker.height),
                    active ? new Color(1f, 0.32f, 0.28f) : new Color(0.52f, 0.52f, 0.55f));
                FillRect(new Rect(marker.xMax - border, marker.y, border, marker.height),
                    active ? new Color(1f, 0.32f, 0.28f) : new Color(0.52f, 0.52f, 0.55f));
                GUI.Label(marker, (i + 1).ToString(), _importStepStyle);
                GUI.Label(new Rect(centerX - area.width * 0.12f,
                        marker.yMax + 4f * scale, area.width * 0.24f,
                        Mathf.Max(20f, area.yMax - marker.yMax - 3f * scale)),
                    labels[i], _importStepStyle);
            }
        }

        private void DrawImportProgressBar(Rect rect, float progress, float scale)
        {
            FillRect(rect, new Color(0.68f, 0.68f, 0.70f, 0.88f));
            var border = Mathf.Max(1f, 2f * scale);
            var inner = Inset(rect, border);
            FillRect(inner, new Color(0.12f, 0.12f, 0.14f, 1f));
            var fillWidth = inner.width * Mathf.Clamp01(progress);
            if (fillWidth > 0f)
            {
                FillRect(new Rect(inner.x, inner.y, fillWidth, inner.height),
                    new Color(0.82f, 0.02f, 0.015f, 1f));
                var markerWidth = Mathf.Max(2f, 3f * scale);
                FillRect(new Rect(Mathf.Min(inner.xMax - markerWidth,
                        inner.x + fillWidth - markerWidth * 0.5f), rect.y,
                        markerWidth, rect.height), Color.white);
            }
        }

        private static int ImportStage(string status, float progress, bool running,
            bool initializationAttempted)
        {
            if (initializationAttempted || progress >= 0.995f || ContainsImportText(status, "导入成功"))
            {
                return 3;
            }
            if (progress >= 0.1f || ContainsImportText(status, "解压"))
            {
                return 2;
            }
            if (running || ContainsImportText(status, "校验") ||
                ContainsImportText(status, "SHA-256") || ContainsImportText(status, "已选择"))
            {
                return 1;
            }
            return 0;
        }

        private static string ImportHeadline(string status, bool running,
            bool initializationAttempted)
        {
            if (IsImportFailure(status)) return "数据包导入失败";
            if (initializationAttempted &&
                (ContainsImportText(status, "failed") || ContainsImportText(status, "fault")))
                return "游戏启动失败";
            if (initializationAttempted) return "正在启动游戏";
            if (ContainsImportText(status, "解压")) return "正在解压并校验";
            if (ContainsImportText(status, "SHA-256") || ContainsImportText(status, "验证"))
                return "正在验证数据包";
            if (ContainsImportText(status, "读取文件清单")) return "正在读取文件清单";
            if (ContainsImportText(status, "导入成功")) return "数据包导入完成";
            if (running || ContainsImportText(status, "已选择")) return "正在准备校验";
            return "请选择对应章节的数据包";
        }

        private static string ImportSecurityStatus(int stage)
        {
            if (stage >= 3) return "数据包校验完成，正在准备游戏资源";
            if (stage >= 2) return "整包 SHA-256 已通过，正在逐文件校验";
            if (stage == 1) return "正在进行整包 SHA-256 校验";
            return "将验证整包 SHA-256 与每个文件的完整性";
        }

        private static bool IsImportFailure(string status)
        {
            return ContainsImportText(status, "导入失败") ||
                   ContainsImportText(status, "未找到所选数据包") ||
                   ContainsImportText(status, "复制数据包失败") ||
                   ContainsImportText(status, "无法打开 iOS 文件选择器") ||
                   ContainsImportText(status, "不支持 iOS 文件选择器") ||
                   ContainsImportText(status, "未能读取所选文件") ||
                   ContainsImportText(status, "没有选中数据包");
        }

        private static bool ContainsImportText(string value, string expected)
        {
            return !string.IsNullOrEmpty(value) &&
                   value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool UiConsumesPoint(Vector2 guiPoint)
        {
            if (_runtime == null || _host == null)
            {
                return true;
            }
            if (_host.MovieVisible)
            {
                // A movie is a full-screen modal even when it is letterboxed.  Do not let
                // stale title/gameplay controls consume taps in the black bars; every tap
                // must reach HandleInput, where it can only skip the current movie.
                return false;
            }
            if (_host.TitleVisible || _host.TipsChapterVisible || _host.TipsListVisible ||
                _host.FragmentChapterVisible || _host.FragmentListVisible ||
                IsModalVisible || _host.ChoiceVisible)
            {
                return true;
            }
            if (_host.HistoryVisible)
            {
                return true;
            }
            if (_host.CreditsVisible)
            {
                return false;
            }
            if (_host.ChapterPreviewVisible)
            {
                return true;
            }
            if (!_host.GameplayUiVisible || (!_host.SavingEnabled && !_host.TipReading) ||
                !_host.InterfaceEnabled)
            {
                return false;
            }
            var safe = GetGuiSafeArea();
            var scale = UiScale;
            var railWidth = 98f * scale;
            var buttonHeight = 44f * scale;
            var x = safe.xMax - railWidth - 12f * scale;
            var y = safe.y + safe.height * 0.52f;
            for (var i = 0; i < 4; i++)
            {
                if (new Rect(x, y + i * (buttonHeight + 7f * scale),
                        railWidth, buttonHeight).Contains(guiPoint))
                {
                    return true;
                }
            }

            if (_host.SavingEnabled)
            {
                var quickWidth = 150f * scale;
                var quickY = safe.yMax - 43f * scale;
                if (new Rect(safe.xMax - quickWidth * 2f - 22f * scale,
                        quickY, quickWidth, 35f * scale).Contains(guiPoint) ||
                    new Rect(safe.xMax - quickWidth - 12f * scale,
                        quickY, quickWidth, 35f * scale).Contains(guiPoint))
                {
                    return true;
                }
            }
            return false;
        }

        private void CloseAllModals()
        {
            _settingsVisible = false;
            _helpVisible = false;
            _systemMenuVisible = false;
            _saveLoadVisible = false;
            _extrasVisible = false;
            _chapterJumpVisible = false;
            _fragment51ContinuationNoticeVisible = false;
            _deleteConfirmSlot = -1;
            _returnTitleConfirm = false;
            _returnTitleSaveFailed = false;
        }

        private void SuppressInput()
        {
            _suppressInputUntilFrame = Time.frameCount + 2;
        }

        private void ShowToast(string message)
        {
            _toast = message ?? string.Empty;
            _toastUntil = Time.unscaledTime + 2.4f;
        }

        private void DrawToast()
        {
            if (string.IsNullOrEmpty(_toast) || Time.unscaledTime >= _toastUntil)
            {
                return;
            }
            var safe = GetGuiSafeArea();
            var scale = UiScale;
            var width = Mathf.Min(safe.width - 32f * scale, 760f * scale);
            var rect = new Rect(safe.center.x - width * 0.5f, safe.y + 22f * scale,
                width, 46f * scale);
            DrawPanel(rect, new Color(0.08f, 0f, 0f, 0.94f));
            GUI.Label(rect, _toast, _toastStyle);
        }

        private bool PcButton(Rect rect, string text, bool small = false)
        {
            return GUI.Button(rect, text, small ? _pcSmallButtonStyle : _pcButtonStyle);
        }

        private bool FittedPcButton(Rect rect, string text, int minimumFontSize,
            string wrappedText = null)
        {
            var content = new GUIContent(text ?? string.Empty);
            var style = _pcSmallButtonStyle;
            var measured = style.CalcSize(content);
            if (measured.x <= rect.width - 6f && measured.y <= rect.height - 4f)
            {
                return GUI.Button(rect, content, style);
            }

            var fitted = new GUIStyle(style);
            while (fitted.fontSize > minimumFontSize)
            {
                fitted.fontSize--;
                measured = fitted.CalcSize(content);
                if (measured.x <= rect.width - 6f && measured.y <= rect.height - 4f)
                {
                    break;
                }
            }

            if ((measured.x > rect.width - 6f || measured.y > rect.height - 4f) &&
                !string.IsNullOrEmpty(wrappedText))
            {
                content = new GUIContent(wrappedText);
                fitted = new GUIStyle(style)
                {
                    wordWrap = true,
                    padding = new RectOffset(style.padding.left, style.padding.right, 2, 2)
                };
                measured = fitted.CalcSize(content);
                while (fitted.fontSize > minimumFontSize &&
                       (measured.x > rect.width - 6f || measured.y > rect.height - 4f))
                {
                    fitted.fontSize--;
                    measured = fitted.CalcSize(content);
                }
            }
            return GUI.Button(rect, content, fitted);
        }

        private static GUIStyle FitWrappedLabelStyle(GUIStyle source, string text, Rect rect,
            int minimumFontSize)
        {
            var fitted = new GUIStyle(source)
            {
                alignment = TextAnchor.UpperCenter,
                wordWrap = true,
                clipping = TextClipping.Clip
            };
            var content = new GUIContent(text ?? string.Empty);
            while (fitted.fontSize > minimumFontSize &&
                   fitted.CalcHeight(content, rect.width) > rect.height)
            {
                fitted.fontSize--;
            }
            return fitted;
        }

        private void DrawDisabledPcButton(Rect rect, string text, bool small = false)
        {
            var enabled = GUI.enabled;
            GUI.enabled = false;
            GUI.Button(rect, text, small ? _pcSmallButtonStyle : _pcButtonStyle);
            GUI.enabled = enabled;
        }

        private void DrawPanel(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _roundedPanel, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private void DrawPcModalPanel(Rect rect)
        {
            var border = Mathf.Max(1f, 1.5f * UiScale);
            FillRect(rect, new Color(0.88f, 0.88f, 0.88f, 0.72f));
            FillRect(Inset(rect, border), new Color(0.005f, 0.005f, 0.008f, 0.91f));
        }

        private void FillRect(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, _solidWhite, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private void DrawModalShade(Rect safe)
        {
            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.52f);
            GUI.DrawTexture(safe, _solidWhite);
            GUI.color = previous;
        }

        private void DrawSectionHeader(Rect panel, string title)
        {
            var scale = UiScale;
            var rect = new Rect(panel.x + 18f * scale, panel.y + 14f * scale,
                Mathf.Min(panel.width * 0.48f, 470f * scale), 40f * scale);
            GUI.DrawTexture(rect, _sectionHeader, ScaleMode.StretchToFill, true);
            GUI.Label(new Rect(rect.x + 20f * scale, rect.y, rect.width - 30f * scale, rect.height),
                title, _sectionHeaderStyle);
        }

        private void DrawShadowLabel(Rect rect, string text, GUIStyle style)
        {
            var original = style.normal.textColor;
            style.normal.textColor = Color.black;
            GUI.Label(new Rect(rect.x + 3f * UiScale, rect.y + 3f * UiScale, rect.width, rect.height), text, style);
            style.normal.textColor = original;
            GUI.Label(rect, text, style);
        }

        // 当前方案把相对字号（PC 的 <size=-2>/<size=+4> 语义）转换为绝对字号，
        // 以规避 IMGUI 渲染路径对相对字号支持不确定的问题（设备观察：标签被吞
        // 但字号不变）；实际效果仍待 GitHub Actions 构建后的真机验证。
        // 只影响本次绘制的文本副本，不修改 Host 的原始 Dialogue，也不进入历史/存档。
        private static string NormalizeSizeTagsForDraw(string text, GUIStyle style)
        {
            return Higurashi.IOS.Playback.RichTextSizeNormalize.Normalize(text, style.fontSize);
        }

        private void DrawDialogueLabel(Rect rect, string text, GUIStyle style,
            bool stripRichTextForOutline = false)
        {
            var original = style.normal.textColor;
            var outlineDistance = Mathf.Max(1f,
                (stripRichTextForOutline ? 1.65f : 1.2f) * UiScale);
            var shadowDistance = Mathf.Max(1f,
                (stripRichTextForOutline ? 2.2f : 1.8f) * UiScale);
            // Only strip <color> tags for the black shadow/outline so <size>,
            // <b> and <i> keep exact glyph metrics and line wraps aligned with
            // the foreground fill text.
            var outlineText = stripRichTextForOutline
                ? Higurashi.IOS.Playback.RichTextSizeNormalize.StripColorTags(text)
                : text;

            // Keep the script-selected fill color, but separate it from bright backgrounds.
            style.normal.textColor = new Color(0f, 0f, 0f, original.a * 0.45f);
            GUI.Label(new Rect(rect.x + shadowDistance, rect.y + shadowDistance,
                rect.width, rect.height), outlineText, style);

            style.normal.textColor = new Color(0f, 0f, 0f,
                Mathf.Clamp01(original.a));
            for (var y = -1; y <= 1; y++)
            {
                for (var x = -1; x <= 1; x++)
                {
                    if (x == 0 && y == 0)
                    {
                        continue;
                    }

                    GUI.Label(new Rect(
                        rect.x + x * outlineDistance,
                        rect.y + y * outlineDistance,
                        rect.width,
                        rect.height), outlineText, style);
                }
            }

            style.normal.textColor = original;
            GUI.Label(rect, text, style);
        }

        private void DrawOutlinedLabel(Rect rect, string text, GUIStyle style)
        {
            var original = style.normal.textColor;
            var distance = Mathf.Max(2f, 2f * UiScale);
            style.normal.textColor = Color.black;
            for (var y = -1; y <= 1; y++)
            {
                for (var x = -1; x <= 1; x++)
                {
                    if (x == 0 && y == 0)
                    {
                        continue;
                    }
                    GUI.Label(new Rect(
                        rect.x + x * distance,
                        rect.y + y * distance,
                        rect.width,
                        rect.height), text, style);
                }
            }
            style.normal.textColor = original;
            GUI.Label(rect, text, style);
        }

        private Rect GetContentRect()
        {
            var safe = GetGuiSafeArea();
            var fitted = AspectFitLayout.Fit(
                safe.x, safe.y, safe.width, safe.height, GetPresentationAspect());
            return new Rect(fitted.X, fitted.Y, fitted.Width, fitted.Height);
        }

        private Rect GetPresentationContentRect()
        {
            var content = GetContentRect();
            var presentationOffset = _host.PresentationOffset * (content.height / 480f);
            content.position += presentationOffset;
            var baseContent = content;
            var scale = _host.PresentationScale;
            var translation = _host.PresentationTranslation * (baseContent.height / 480f);
            return new Rect(
                baseContent.center.x - baseContent.width * scale.x * 0.5f + translation.x,
                baseContent.center.y - baseContent.height * scale.y * 0.5f + translation.y,
                baseContent.width * scale.x,
                baseContent.height * scale.y);
        }

        private float GetPresentationAspect()
        {
            var current = _host.BackgroundTexture;
            var previous = _host.PreviousBackgroundTexture;
            var fallback = PresentationAspectPolicy.AspectForBackgroundStyle(
                _settings == null ? 0 : _settings.backgroundStyleIndex);
            return PresentationAspectPolicy.AspectForSceneTextures(
                current == null ? null : current.name,
                current == null ? 0 : current.width,
                current == null ? 0 : current.height,
                previous == null ? null : previous.name,
                previous == null ? 0 : previous.width,
                previous == null ? 0 : previous.height,
                _host.LastRealBackgroundAspect,
                fallback);
        }

        private void EnsureStyles()
        {
            var safeHeight = GetGuiSafeArea().height;
            if (_titleStyle != null && Mathf.Abs(_styledForHeight - safeHeight) < 2f)
            {
                GUI.skin.font = _uiFont;
                return;
            }

            if (_solidWhite == null)
            {
                _solidWhite = NewSolidTexture(Color.white);
                _buttonNormal = NewRoundedTexture(new Color(0.015f, 0.015f, 0.018f, 0.98f), Color.white);
                _buttonHover = NewRoundedTexture(new Color(0.55f, 0.015f, 0.015f, 0.98f), Color.white);
                _buttonActive = NewRoundedTexture(new Color(0.85f, 0.025f, 0.015f, 0.98f), Color.white);
                _roundedPanel = NewRoundedTexture(Color.white, new Color(1f, 1f, 1f, 0.7f));
                _sliderTrack = NewRoundedTexture(new Color(0.015f, 0.015f, 0.018f, 1f), Color.white);
                _sliderFill = NewRoundedTexture(new Color(0.8f, 0.025f, 0.015f, 1f), Color.white);
                _sliderThumb = NewRoundedTexture(new Color(0.92f, 0.03f, 0.02f, 1f), Color.white);
                _sectionHeader = NewSectionHeaderTexture();
                _transparent = NewSolidTexture(Color.clear);
            }
            if (_uiFont == null)
            {
                _uiFont = CreateCjkFont();
            }
            GUI.skin.font = _uiFont;

            var textScale = Mathf.Clamp(_settings != null ? _settings.textScale : 100, 80, 150) / 100f;
            _titleStyle = MakeStyle(FontPixels(0.043f, 34, 72) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _speakerStyle = MakeStyle(FontPixels(0.029f, 25, 47) * textScale,
                TextAnchor.MiddleLeft, FontStyle.Bold, new Color(1f, 0.18f, 0.12f));
            _speakerStyle.richText = true;
            _dialogueStyle = MakeStyle(FontPixels(0.032f, 29, 54) * textScale,
                TextAnchor.UpperLeft, FontStyle.Normal, Color.white);
            _dialogueStyle.wordWrap = true;
            _dialogueStyle.richText = true;
            _historyStyle = new GUIStyle(_dialogueStyle)
            {
                richText = true
            };
            _statusStyle = MakeStyle(FontPixels(0.021f, 19, 35) * textScale,
                TextAnchor.UpperLeft, FontStyle.Normal, new Color(0.92f, 0.92f, 0.92f));
            _statusStyle.wordWrap = true;
            _saveSummaryStyle = MakeStyle(FontPixels(0.015f, 13, 24) * textScale,
                TextAnchor.UpperLeft, FontStyle.Normal, new Color(0.92f, 0.92f, 0.92f));
            _saveSummaryStyle.wordWrap = true;
            _tipCardStyle = MakeStyle(FontPixels(0.015f, 13, 23) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _tipCardStyle.wordWrap = true;
            _panelTitleStyle = MakeStyle(FontPixels(0.026f, 23, 43) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _sectionHeaderStyle = MakeStyle(FontPixels(0.027f, 24, 44) * textScale,
                TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
            _toastStyle = MakeStyle(FontPixels(0.021f, 18, 32) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _toastStyle.wordWrap = false;
            _portTitleStyle = MakeStyle(FontPixels(0.026f, 23, 42) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _portSubtitleStyle = MakeStyle(FontPixels(0.017f, 16, 28) * textScale,
                TextAnchor.MiddleCenter, FontStyle.Normal, new Color(0.96f, 0.96f, 0.96f));
            _importTitleStyle = MakeStyle(FontPixels(0.034f, 27, 54),
                TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
            _importStepStyle = MakeStyle(FontPixels(0.017f, 13, 25),
                TextAnchor.MiddleCenter, FontStyle.Bold, Color.white);
            _importStatusStyle = MakeStyle(FontPixels(0.030f, 23, 46),
                TextAnchor.MiddleLeft, FontStyle.Bold, Color.white);
            _importPercentStyle = MakeStyle(FontPixels(0.038f, 28, 58),
                TextAnchor.MiddleRight, FontStyle.Normal, Color.white);
            _importDetailStyle = MakeStyle(FontPixels(0.016f, 13, 25),
                TextAnchor.MiddleLeft, FontStyle.Normal, new Color(0.68f, 0.68f, 0.72f));
            _importDetailStyle.clipping = TextClipping.Clip;
            _importDetailRightStyle = new GUIStyle(_importDetailStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            _pcButtonStyle = MakeButtonStyle(FontPixels(0.029f, 26, 48) * textScale);
            _pcSmallButtonStyle = MakeButtonStyle(FontPixels(0.020f, 18, 34) * textScale);
            _slotStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = _buttonNormal },
                border = new RectOffset(18, 18, 18, 18),
                padding = new RectOffset(10, 10, 8, 8)
            };
            _sliderStyle = new GUIStyle(GUI.skin.horizontalSlider)
            {
                normal = { background = _transparent },
                fixedHeight = 26f * UiScale
            };
            _sliderThumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                normal = { background = _sliderThumb },
                hover = { background = _sliderThumb },
                active = { background = _sliderThumb },
                fixedWidth = 28f * UiScale,
                fixedHeight = 28f * UiScale
            };
            _styledForHeight = safeHeight;
        }

        private GUIStyle MakeButtonStyle(float fontSize)
        {
            var style = new GUIStyle(GUI.skin.button)
            {
                font = _uiFont,
                fontSize = Mathf.RoundToInt(fontSize),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(20, 20, 20, 20),
                padding = new RectOffset(12, 12, 5, 5)
            };
            style.normal.background = _buttonNormal;
            style.hover.background = _buttonHover;
            style.active.background = _buttonActive;
            style.focused.background = _buttonHover;
            style.normal.textColor = Color.white;
            style.hover.textColor = Color.white;
            style.active.textColor = Color.white;
            style.focused.textColor = Color.white;
            return style;
        }

        private static Font CreateCjkFont()
        {
            try
            {
                return Font.CreateDynamicFontFromOSFont(new[]
                {
                    "PingFang SC", "PingFang TC", "Hiragino Sans GB", "Hiragino Sans",
                    "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC", "Arial Unicode MS"
                }, 48);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Unable to create a CJK system font: " + exception.Message);
                return GUI.skin.font;
            }
        }

        private static Texture2D NewSolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static Texture2D NewSectionHeaderTexture()
        {
            const int width = 256;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[width * height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var t = x / (width - 1f);
                    var fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 1f, t));
                    pixels[y * width + x] = Color.Lerp(
                        new Color(0.84f, 0.025f, 0.015f, 0.96f),
                        new Color(0.015f, 0.008f, 0.01f, 0.96f), fade);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static Texture2D NewRoundedTexture(Color fill, Color border)
        {
            const int size = 64;
            const float radius = 15f;
            const float borderWidth = 2.5f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Max(radius - x, 0f, x - (size - 1f - radius));
                    var dy = Mathf.Max(radius - y, 0f, y - (size - 1f - radius));
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var outsideAlpha = Mathf.Clamp01(radius + 0.5f - distance);
                    var borderBlend = Mathf.Clamp01(distance - (radius - borderWidth));
                    var color = Color.Lerp(fill, border, borderBlend);
                    color.a *= outsideAlpha;
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private float FontPixels(float heightFraction, int minimum, int maximum)
        {
            return Mathf.Clamp(GetGuiSafeArea().height * heightFraction, minimum, maximum);
        }

        private static GUIStyle MakeStyle(float fontSize, TextAnchor alignment,
            FontStyle fontStyle, Color color)
        {
            var style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(fontSize),
                alignment = alignment,
                fontStyle = fontStyle
            };
            style.normal.textColor = color;
            return style;
        }

        private static int Next(int value, int count)
        {
            return count <= 0 ? 0 : (value + 1) % count;
        }

        private static bool IsEndrollTexture(string textureName)
        {
            return PresentationAspectPolicy.IsEndrollTexture(textureName);
        }

        private void DrawEndrollTexture(Rect content, PresentationLayer layer)
        {
            layer.GetRenderState(out var x, out var y, out var z, out var alpha);
            // End-roll bitmaps are exported at 3x resolution. Script positions
            // remain in the original 640x480 canvas and scale from the current
            // safe-area content, so all iPhone/iPad sizes use the same framing.
            var logicalWidth = Mathf.Max(1f, layer.Texture.width / 3f);
            var logicalHeight = Mathf.Max(1f, layer.Texture.height / 3f);
            DrawPresentationTexture(content, layer.Texture, x, y, z, alpha,
                layer.IsCentered, content.height / 480f, false,
                Mathf.RoundToInt(logicalWidth), Mathf.RoundToInt(logicalHeight),
                layer.Filter, false, requestedName: layer.TextureName);
        }

        private static MobileChoiceMode NextChoiceMode(MobileChoiceMode mode)
        {
            return (MobileChoiceMode)(((int)mode + 1) % 3);
        }

        private static bool SupportsChapterChoiceMode()
        {
            var episode = HigurashiActiveChapter.Profile.EpisodeNumber;
            return episode >= 4 && episode <= 6;
        }

        private static string ChoiceModeName(MobileChoiceMode mode)
        {
            switch (mode)
            {
                case MobileChoiceMode.AdditionalChoices: return "有分支选项";
                case MobileChoiceMode.AdditionalChoicesWithAnswer: return "有分支选项（标记正确答案）";
                default: return "无分支选项";
            }
        }

        private static Rect Inset(Rect rect, float amount)
        {
            return new Rect(rect.x + amount, rect.y + amount,
                rect.width - amount * 2f, rect.height - amount * 2f);
        }

        private static Rect GetGuiSafeArea()
        {
            var safe = Screen.safeArea;
            return new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        }

        private readonly struct GuiEnabledScope : IDisposable
        {
            private readonly bool _previous;

            public GuiEnabledScope(bool enabled)
            {
                _previous = GUI.enabled;
                GUI.enabled = enabled;
            }

            public void Dispose()
            {
                GUI.enabled = _previous;
            }
        }
    }
}
