using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Archer.Scripts.View;

namespace Archer.Editor
{
    /// <summary>
    /// Builds the boot splash scene (Assets/Scenes/Splash.unity): the Jolly Badger Games studio
    /// logo on a warm off-white card, then the Balloon Archer logo over the twilight sky, driven
    /// by SplashSequence, which hands off to MainMenu through SceneLoader.
    ///
    /// Recreates the scene from scratch on every run and writes the build list as
    /// Splash, MainMenu, GameScene so the splash is the first thing the game loads.
    /// </summary>
    public static class SplashBuilder
    {
        private const string ScenePath = "Assets/Scenes/Splash.unity";
        private const string StudioLogoPath = "Assets/Art/UI/StudioLogo.png";
        private const string GameLogoPath = "Assets/Art/UI/Logo.png";
        private const string SkyPath = "Assets/Art/Background/Sky.png";

        private static readonly string[] BuildScenes =
        {
            ScenePath,
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/GameScene.unity",
        };

        private static readonly Color StudioBackground = new Color32(0xF7, 0xF3, 0xEE, 0xFF);
        // Matches the top of the twilight sky, so the camera clear colour never flashes.
        private static readonly Color CameraClear = new Color32(0x1E, 0x24, 0x4A, 0xFF);

        [MenuItem("Archer/Scenes/Build Splash Scene")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SplashBuilder] Exit play mode before building the splash scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite studioLogo = AssetDatabase.LoadAssetAtPath<Sprite>(StudioLogoPath);
            Sprite gameLogo = AssetDatabase.LoadAssetAtPath<Sprite>(GameLogoPath);
            Sprite sky = AssetDatabase.LoadAssetAtPath<Sprite>(SkyPath);
            if (studioLogo == null || gameLogo == null || sky == null)
            {
                Debug.LogError("[SplashBuilder] Missing sprite(s): " + StudioLogoPath + ", " + GameLogoPath + ", " + SkyPath);
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = CameraClear;

            GameObject canvasGo = new GameObject("Splash Canvas",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1980f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            RectTransform root = (RectTransform)canvasGo.transform;

            // Game layer first so the studio layer draws on top while both exist.
            CanvasGroup gameLayer = CreateLayer("GameLayer", root);
            RectTransform skyRect = UIStyle.CreateRect("Sky", gameLayer.transform);
            Image skyImage = skyRect.gameObject.AddComponent<Image>();
            skyImage.sprite = sky;
            skyImage.raycastTarget = false;
            UIStyle.Centre(skyRect, sky.rect.width, sky.rect.height);
            // Cover the screen at any aspect ratio, cropping rather than leaving bars.
            AspectRatioFitter skyFit = skyRect.gameObject.AddComponent<AspectRatioFitter>();
            skyFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            skyFit.aspectRatio = sky.rect.width / sky.rect.height;
            RectTransform gameLogoRect = CreateLogo("GameLogo", gameLayer.transform, gameLogo, 600f);

            CanvasGroup studioLayer = CreateLayer("StudioLayer", root);
            RectTransform card = UIStyle.Stretch(UIStyle.CreateRect("Background", studioLayer.transform));
            Image cardImage = card.gameObject.AddComponent<Image>();
            cardImage.color = StudioBackground;
            cardImage.raycastTarget = false;
            CreateLogo("StudioLogo", studioLayer.transform, studioLogo, 490f);

            GameObject sequenceGo = new GameObject("SplashSequence");
            SplashSequence sequence = sequenceGo.AddComponent<SplashSequence>();
            SerializedObject so = new SerializedObject(sequence);
            so.FindProperty("studioLayer").objectReferenceValue = studioLayer;
            so.FindProperty("gameLayer").objectReferenceValue = gameLayer;
            so.FindProperty("gameLogo").objectReferenceValue = gameLogoRect;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = BuildScenes
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();

            Debug.Log("[SplashBuilder] Built " + ScenePath + "; build list: " + string.Join(", ", BuildScenes));
        }

        private static CanvasGroup CreateLayer(string name, RectTransform parent)
        {
            RectTransform layer = UIStyle.Stretch(UIStyle.CreateRect(name, parent));
            CanvasGroup group = layer.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        /// <summary>A centred logo, `height` canvas units tall, keeping the sprite's aspect.</summary>
        private static RectTransform CreateLogo(string name, Transform parent, Sprite sprite, float height)
        {
            RectTransform rect = UIStyle.CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            float width = height * sprite.rect.width / sprite.rect.height;
            UIStyle.Centre(rect, width, height);
            return rect;
        }
    }
}
