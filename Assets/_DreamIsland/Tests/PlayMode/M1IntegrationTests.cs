using System.Collections;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.Player;
using DreamIsland.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DreamIsland.Tests.PlayMode
{
    public class M1IntegrationTests
    {
        private readonly InputTestFixture _input = new InputTestFixture();
        private Keyboard _keyboard;
        private Mouse _mouse;

        private GameBootstrapper _bootstrapper;
        private PlayerMotor2D _motor;
        private PlayerInteractor _interactor;
        private Animator _playerAnimator;
        private CameraFollow2D _cameraFollow;
        private IslandBounds2D _bounds;
        private InteractionPromptUI _promptUi;
        private MessageBannerUI _bannerUi;
        private PausePanelUI _pauseUi;
        private SignpostInteractable _signpost;

        [UnitySetUp]
        public IEnumerator UnitySetUp()
        {
            _input.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();

            AsyncOperation op = SceneManager.LoadSceneAsync("Assets/_DreamIsland/Scenes/Game.unity", LoadSceneMode.Single);
            while (!op.isDone)
            {
                yield return null;
            }

            yield return null;

            _bootstrapper = Object.FindAnyObjectByType<GameBootstrapper>();
            _motor = Object.FindAnyObjectByType<PlayerMotor2D>();
            _interactor = Object.FindAnyObjectByType<PlayerInteractor>();
            _playerAnimator = _motor != null ? _motor.GetComponent<Animator>() : null;
            _cameraFollow = Object.FindAnyObjectByType<CameraFollow2D>();
            _bounds = Object.FindAnyObjectByType<IslandBounds2D>();
            _promptUi = Object.FindAnyObjectByType<InteractionPromptUI>(FindObjectsInactive.Include);
            _bannerUi = Object.FindAnyObjectByType<MessageBannerUI>(FindObjectsInactive.Include);
            _pauseUi = Object.FindAnyObjectByType<PausePanelUI>(FindObjectsInactive.Include);
            _signpost = Object.FindAnyObjectByType<SignpostInteractable>();
        }

        [UnityTearDown]
        public IEnumerator UnityTearDown()
        {
            Time.timeScale = 1f;
            _input.TearDown();
            yield return null;
        }

        [UnityTest]
        public IEnumerator QA001_AC010_GameSceneLoads_WithValidBootstrapperAndSystems()
        {
            Assert.IsNotNull(_bootstrapper);
            Assert.IsNotNull(_bootstrapper.GameStateService);
            Assert.IsNotNull(_motor);
            Assert.IsNotNull(_interactor);
            Assert.IsNotNull(_playerAnimator);
            Assert.IsNotNull(_cameraFollow);
            Assert.IsNotNull(_bounds);
            Assert.IsNotNull(_promptUi);
            Assert.IsNotNull(_bannerUi);
            Assert.IsNotNull(_pauseUi);
            Assert.IsNotNull(_signpost);

            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator QA010_QA011_AC011_PlayerMoves8Directions_NormalizedSpeedAndAnimatorUpdates()
        {
            Vector3 startPos = _motor.transform.position;

            // Cardinal Right (D)
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.25f);
            bool movingRight = _playerAnimator.GetBool("IsMoving");
            float moveXRight = _playerAnimator.GetFloat("MoveX");
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            Vector3 cardinalDelta = _motor.transform.position - startPos;
            Assert.That(cardinalDelta.x, Is.GreaterThan(0.5f), "Player should move right when holding D.");
            Assert.That(Mathf.Abs(cardinalDelta.y), Is.LessThan(0.05f));
            Assert.IsTrue(movingRight);
            Assert.That(moveXRight, Is.GreaterThan(0.5f));

            // Reset to clean spawn for diagonal test
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(0f, -1f);
            rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            Vector3 diagStart = _motor.transform.position;
            _input.Press(_keyboard.wKey);
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.25f);
            _input.Release(_keyboard.wKey);
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            Vector3 diagDelta = _motor.transform.position - diagStart;
            Assert.That(diagDelta.x, Is.GreaterThan(0.35f));
            Assert.That(diagDelta.y, Is.GreaterThan(0.35f));
            Assert.That(
                diagDelta.magnitude,
                Is.EqualTo(cardinalDelta.magnitude).Within(cardinalDelta.magnitude * 0.10f),
                "Diagonal movement speed must match cardinal speed (normalized vector).");

            // Cardinal Left (A) and Down (S)
            Vector3 beforeLeft = _motor.transform.position;
            _input.Press(_keyboard.aKey);
            yield return new WaitForSeconds(0.15f);
            _input.Release(_keyboard.aKey);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(_motor.transform.position.x, Is.LessThan(beforeLeft.x - 0.25f));

            Vector3 beforeDown = _motor.transform.position;
            _input.Press(_keyboard.sKey);
            yield return new WaitForSeconds(0.15f);
            _input.Release(_keyboard.sKey);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(_motor.transform.position.y, Is.LessThan(beforeDown.y - 0.25f));
            Assert.IsFalse(_playerAnimator.GetBool("IsMoving"));
        }

        [UnityTest]
        public IEnumerator QA012_QA015_AC012_PlayerCannotWalkThroughCottageOrWater()
        {
            // Walk straight up into Cottage obstacle
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(0f, 1.8f);
            rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            _input.Press(_keyboard.wKey);
            yield return new WaitForSeconds(0.8f);
            _input.Release(_keyboard.wKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(_motor.transform.position.y, Is.LessThan(3.75f),
                "Player must be blocked by Cottage collision.");

            // Walk down off wooden dock toward deep water collider
            rb.position = new Vector2(0.5f, -6.2f);
            rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            _input.Press(_keyboard.sKey);
            yield return new WaitForSeconds(0.8f);
            _input.Release(_keyboard.sKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(_motor.transform.position.y, Is.GreaterThan(-8.1f),
                "Player must be blocked by Water collision and stay in playable area.");
        }

        [UnityTest]
        public IEnumerator QA013_AC012_CameraStaysClampedWithinIslandBounds()
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(9.2f, 5.2f);
            rb.linearVelocity = Vector2.zero;
            _cameraFollow.SnapToTarget();
            yield return null;

            Camera cam = _cameraFollow.GetComponent<Camera>();
            Bounds worldBounds = _bounds.WorldBounds;
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Vector3 camPos = cam.transform.position;

            Assert.That(camPos.x + halfW, Is.LessThanOrEqualTo(worldBounds.max.x + 0.02f));
            Assert.That(camPos.x - halfW, Is.GreaterThanOrEqualTo(worldBounds.min.x - 0.02f));
            Assert.That(camPos.y + halfH, Is.LessThanOrEqualTo(worldBounds.max.y + 0.02f));
            Assert.That(camPos.y - halfH, Is.GreaterThanOrEqualTo(worldBounds.min.y - 0.02f));
        }

        [UnityTest]
        public IEnumerator QA016_AC013_InteractionPromptAppearsNearSignpost_AndExecutesOncePerCooldown()
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(1.15f, -1.0f);
            rb.linearVelocity = Vector2.zero;

            // Brief press right so facing direction points at Signpost (2.2, -1.0)
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.05f);
            _input.Release(_keyboard.dKey);
            yield return null;

            Assert.IsNotNull(_interactor.CurrentTarget, "Signpost should be detected as interaction target.");
            Assert.IsTrue(_promptUi.IsVisible, "InteractionPrompt UI should be visible.");
            Assert.That(_promptUi.DisplayedText, Does.Contain("Đọc biển chỉ dẫn"));

            int beforeCount = _signpost.InteractCount;
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;

            Assert.That(_signpost.InteractCount, Is.EqualTo(beforeCount + 1));
            Assert.IsTrue(_bannerUi.IsVisible);
            Assert.That(_bannerUi.CurrentMessage, Does.Contain("Đảo Mơ"));

            // Rapid second press inside cooldown must not double-trigger
            _input.PressAndRelease(_keyboard.eKey);
            yield return null;
            Assert.That(_signpost.InteractCount, Is.EqualTo(beforeCount + 1));
        }

        [UnityTest]
        public IEnumerator QA014_AC014_PauseLocksMovementAndInteraction_AndResumesCleanly()
        {
            var rb = _motor.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(1.15f, -1.0f);
            rb.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            yield return null;

            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.05f);
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            int interactCountBeforePause = _signpost.InteractCount;

            // Press Escape to Pause
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;

            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Paused));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(rb.linearVelocity, Is.EqualTo(Vector2.zero));
            Assert.IsTrue(_pauseUi.IsOpen);
            Assert.IsFalse(_promptUi.IsVisible);

            Vector3 posWhilePaused = _motor.transform.position;

            // Try moving and interacting while paused
            _input.Press(_keyboard.wKey);
            _input.PressAndRelease(_keyboard.eKey);
            yield return new WaitForSecondsRealtime(0.15f);
            _input.Release(_keyboard.wKey);
            yield return null;

            Assert.That(_motor.transform.position, Is.EqualTo(posWhilePaused));
            Assert.That(_signpost.InteractCount, Is.EqualTo(interactCountBeforePause));

            // Press Escape again to Resume
            _input.PressAndRelease(_keyboard.escapeKey);
            yield return null;

            Assert.That(_bootstrapper.GameStateService.CurrentState, Is.EqualTo(GameState.Playing));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.IsFalse(_pauseUi.IsOpen);

            // Verify movement and interaction resume cleanly after unpausing
            _input.Press(_keyboard.dKey);
            yield return new WaitForSeconds(0.10f);
            _input.Release(_keyboard.dKey);
            yield return new WaitForFixedUpdate();
            yield return null;

            Assert.That(_motor.transform.position.x, Is.GreaterThan(posWhilePaused.x + 0.1f));
        }
    }
}
