using System.Collections.Generic;
using DreamIsland.Core;
using DreamIsland.Interaction;
using DreamIsland.Player;
using NUnit.Framework;
using UnityEngine;

namespace DreamIsland.Tests.EditMode
{
    public class M1DomainTests
    {
        [Test]
        public void MovementMath_NormalizesDiagonalToUnitLength()
        {
            Vector2 normalized = MovementMath.NormalizeMoveInput(new Vector2(1f, 1f));
            Assert.That(normalized.magnitude, Is.EqualTo(1f).Within(1e-5f));
            Assert.That(normalized.x, Is.EqualTo(normalized.y).Within(1e-5f));
        }

        [Test]
        public void MovementMath_PreservesCardinalDirections_AndZerosDeadzone()
        {
            Assert.That(MovementMath.NormalizeMoveInput(Vector2.right), Is.EqualTo(Vector2.right));
            Assert.That(MovementMath.NormalizeMoveInput(Vector2.up), Is.EqualTo(Vector2.up));
            Assert.That(MovementMath.NormalizeMoveInput(new Vector2(0.01f, -0.02f)), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void CameraBoundsCalculator_ClampsCameraWithinBounds()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(28f, 20f, 1f));
            // orthoSize = 5, aspect = 16/9 => halfHeight = 5, halfWidth = 8.8889
            // valid X in [-5.1111, 5.1111], valid Y in [-5, 5]
            Vector3 clamped = CameraBoundsCalculator.ClampCameraPosition(
                new Vector3(14f, -12f, -10f),
                bounds,
                5f,
                16f / 9f);

            float expectedHalfWidth = 5f * (16f / 9f);
            Assert.That(clamped.x, Is.EqualTo(14f - expectedHalfWidth).Within(1e-4f));
            Assert.That(clamped.y, Is.EqualTo(-5f).Within(1e-4f));
            Assert.That(clamped.z, Is.EqualTo(-10f));
        }

        [Test]
        public void CameraBoundsCalculator_CentersWhenBoundsSmallerThanViewport()
        {
            var bounds = new Bounds(new Vector3(2f, -1f, 0f), new Vector3(8f, 6f, 1f));
            Vector3 clamped = CameraBoundsCalculator.ClampCameraPosition(
                new Vector3(10f, 10f, -10f),
                bounds,
                5f,
                16f / 9f);

            Assert.That(clamped.x, Is.EqualTo(2f).Within(1e-4f));
            Assert.That(clamped.y, Is.EqualTo(-1f).Within(1e-4f));
        }

        [Test]
        public void InteractionTargetSelector_PrefersFacingAndCloserValidTarget()
        {
            var candidates = new List<InteractionCandidate>
            {
                new InteractionCandidate(0, new Vector2(-1.0f, 0f), priority: 1, hasLineOfSight: true),
                new InteractionCandidate(1, new Vector2(1.0f, 0f), priority: 1, hasLineOfSight: true),
                new InteractionCandidate(2, new Vector2(0.5f, 0f), priority: 1, hasLineOfSight: false)
            };

            int chosen = InteractionTargetSelector.SelectBestCandidateIndex(
                Vector2.zero,
                Vector2.right,
                1.6f,
                candidates);

            Assert.That(chosen, Is.EqualTo(1));
        }

        [Test]
        public void InteractionTargetSelector_ReturnsMinusOne_WhenOutOfRange()
        {
            var candidates = new List<InteractionCandidate>
            {
                new InteractionCandidate(0, new Vector2(3f, 0f), priority: 5, hasLineOfSight: true)
            };

            int chosen = InteractionTargetSelector.SelectBestCandidateIndex(
                Vector2.zero,
                Vector2.right,
                1.6f,
                candidates);

            Assert.That(chosen, Is.EqualTo(-1));
        }

        [Test]
        public void GameStateService_LocksGameplayWhenPausedOrPanelOpen_AndFiresEvents()
        {
            var service = new GameStateService(GameState.Playing, controlTimeScale: false);
            int eventCount = 0;
            GameState lastNew = GameState.Playing;
            service.StateChanged += (oldState, newState) =>
            {
                eventCount++;
                lastNew = newState;
            };

            Assert.IsTrue(service.IsGameplayInputAllowed);

            service.TogglePause();
            Assert.That(service.CurrentState, Is.EqualTo(GameState.Paused));
            Assert.IsFalse(service.IsGameplayInputAllowed);
            Assert.IsTrue(service.IsTimePaused);
            Assert.That(eventCount, Is.EqualTo(1));
            Assert.That(lastNew, Is.EqualTo(GameState.Paused));

            service.TogglePause();
            Assert.That(service.CurrentState, Is.EqualTo(GameState.Playing));
            Assert.IsTrue(service.IsGameplayInputAllowed);

            service.SetState(GameState.PanelOpen);
            Assert.IsFalse(service.IsGameplayInputAllowed);
            Assert.IsFalse(service.IsTimePaused);
            Assert.That(eventCount, Is.EqualTo(3));
        }
    }
}
