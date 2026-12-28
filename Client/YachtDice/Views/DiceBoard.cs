using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using YachtDice.Client.Logic.Dice;
using YachtDice.Client.Logic.Game;
using YachtDice.Client.Logic.Logging;
using YachtDice.Utils;

namespace YachtDice.Views
{
    /// <summary>
    /// Shows the five dice of the turn in three dimensions. A roll gathers the dice that are not held in the
    /// hand, near the edge of the table, and throws them: they turn in the air, bounce and land in free places
    /// of the table. The dice that the player holds wait in a row under the table, and a die goes there or
    /// comes back with a short hop when it is held or released. The board never decides a value: it only
    /// shows what the server sent.
    /// </summary>
    internal sealed class DiceBoard
    {
        private const double ViewportWidth = 413;
        private const double ViewportHeight = 560;
        private const double ViewportOffsetX = -62;
        private const double ViewportOffsetY = -135;
        private const double ThrowMilliseconds = 1300;
        private const double GlideMilliseconds = 380;
        private const double GlideStaggerMilliseconds = 45;
        private const double HandDistance = 3;
        private const double HandSpread = 0.9;
        private const double Half = 0.5;
        private const double FullTurnDegrees = 360;
        private const int MinTumbleTurns = 2;
        private const int ExtraTumbleTurns = 2;
        private const double SameSpotTolerance = 0.01;
        private const double NoDuration = 0;
        private const double NoYaw = 0;
        private const int NoValue = 0;
        private const int IdleFaceOffset = 1;

        private readonly Viewport3D _viewport;
        private readonly Die3D[] _dice = new Die3D[HeldDiceSelection.DiceCount];
        private readonly Dictionary<Visual3D, int> _dieIndexByVisual = new Dictionary<Visual3D, int>();
        private readonly DiceThrowAnimation _animation = new DiceThrowAnimation();
        private readonly SecureRandom _random = new SecureRandom();

        /// <summary>
        /// Initializes the board inside a canvas.
        /// </summary>
        /// <param name="canvas">Canvas of the table; the three-dimensional view is bigger than the canvas, so
        /// the row under the table fits in it. Before the first roll each die shows a different face only as
        /// decoration; the real value always comes from the server.</param>
        /// <param name="resources">Element that owns the brushes used by the drawing.</param>
        public DiceBoard(Canvas canvas, FrameworkElement resources)
        {
            Canvas host = canvas ?? throw new ArgumentNullException(nameof(canvas), LogMessages.NullCanvasMessage);
            FrameworkElement owner = resources ?? throw new ArgumentNullException(
                nameof(resources),
                LogMessages.NullResourcesMessage);
            DiceMaterials materials = DiceMaterials.Create(owner);

            _viewport = DiceViewportFactory.Create(ViewportWidth, ViewportHeight);
            _viewport.Cursor = Cursors.Hand;
            Canvas.SetLeft(_viewport, ViewportOffsetX);
            Canvas.SetTop(_viewport, ViewportOffsetY);

            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                var die = new Die3D(materials);

                die.PlaceAt(DiceTableLayout.GetRowSlot(dieIndex), NoYaw, DiceLocation.Table);
                die.ShowValue(ReadValue(Array.Empty<int>(), dieIndex));
                _dice[dieIndex] = die;
                _dieIndexByVisual[die.Body] = dieIndex;
                _viewport.Children.Add(die.Root);
            }

            _viewport.MouseLeftButtonUp += HandleViewportClick;
            host.Children.Add(_viewport);
        }

        /// <summary>
        /// Event triggered when the player clicks a die. It carries the position of the die.
        /// </summary>
        public event Action<int> DieClicked;

        /// <summary>
        /// Shows the dice with their values. The dice that are held go to the row under the table and the ones
        /// that are not held lie on the table; a die that changes place does it with a short hop. It stops a
        /// throw that is still running.
        /// </summary>
        /// <param name="diceValues">Value of each die; a missing or zero value is a die not rolled yet, which
        /// shows a decorative face.</param>
        /// <param name="isHeld">Tells if a die is held, given its position.</param>
        public void Render(IReadOnlyList<int> diceValues, Func<int, bool> isHeld)
        {
            PrepareDice(diceValues);

            List<DiceSlot> occupiedSlots = FindTablePlaces(isHeld);

            MoveDice(isHeld, dieIndex => ReturnToTable(dieIndex, occupiedSlots));
        }

        /// <summary>
        /// Throws the dice that are not held. They go to the hand, fly turning in the air, bounce and land in free
        /// places of the table with the value of the roll on top. The dice that are held stay in the row.
        /// </summary>
        /// <param name="diceValues">Value of each die, as the server rolled it.</param>
        /// <param name="isHeld">Tells if a die is held, given its position.</param>
        public void Roll(IReadOnlyList<int> diceValues, Func<int, bool> isHeld)
        {
            PrepareDice(diceValues);

            var landedSlots = new List<DiceSlot>();

            MoveDice(isHeld, dieIndex => Throw(dieIndex, landedSlots));
        }

        private static int ReadValue(IReadOnlyList<int> diceValues, int dieIndex)
        {
            bool isRolled = dieIndex < diceValues.Count && diceValues[dieIndex] > NoValue;

            return isRolled ? diceValues[dieIndex] : dieIndex + IdleFaceOffset;
        }

        private static int CountHeld(Func<int, bool> isHeld)
        {
            var heldCount = 0;

            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                if (isHeld(dieIndex))
                {
                    heldCount++;
                }
            }

            return heldCount;
        }

        private static DieMotion CreateGlide(DiceSlot endSlot, DiceLocation location, double delayMilliseconds)
        {
            var glide = new DieMotion
            {
                IsThrow = false,
                End = endSlot,
                Location = location,
                DelayMilliseconds = delayMilliseconds,
                DurationMilliseconds = GlideMilliseconds
            };

            return glide;
        }

        private void MoveDice(Func<int, bool> isHeld, Func<int, double> moveFreeDie)
        {
            int rackCount = CountHeld(isHeld);
            double finishMilliseconds = NoDuration;
            var rackPosition = 0;

            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                if (isHeld(dieIndex))
                {
                    finishMilliseconds = Math.Max(finishMilliseconds, SendToRack(dieIndex, rackPosition, rackCount));
                    rackPosition++;
                }
                else
                {
                    finishMilliseconds = Math.Max(finishMilliseconds, moveFreeDie(dieIndex));
                }
            }

            Play(finishMilliseconds);
        }

        private void PrepareDice(IReadOnlyList<int> diceValues)
        {
            _animation.Stop();

            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                _dice[dieIndex].Settle();
                _dice[dieIndex].ShowValue(ReadValue(diceValues, dieIndex));
            }
        }

        private List<DiceSlot> FindTablePlaces(Func<int, bool> isHeld)
        {
            var places = new List<DiceSlot>();

            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                if (!isHeld(dieIndex) && _dice[dieIndex].Location == DiceLocation.Table)
                {
                    places.Add(new DiceSlot(_dice[dieIndex].X, _dice[dieIndex].Z));
                }
            }

            return places;
        }

        private double SendToRack(int dieIndex, int rackPosition, int rackCount)
        {
            Die3D die = _dice[dieIndex];
            DiceSlot slot = DiceTableLayout.GetRackSlot(rackPosition, rackCount);
            bool isThere = die.Location == DiceLocation.Rack
                && Math.Abs(die.X - slot.X) < SameSpotTolerance
                && Math.Abs(die.Z - slot.Z) < SameSpotTolerance;
            double finishMilliseconds = NoDuration;

            if (!isThere)
            {
                DieMotion motion = CreateGlide(slot, DiceLocation.Rack, rackPosition * GlideStaggerMilliseconds);

                motion.YawDegrees = NoYaw;
                die.Begin(motion);
                finishMilliseconds = motion.FinishMilliseconds;
            }

            return finishMilliseconds;
        }

        private double ReturnToTable(int dieIndex, List<DiceSlot> occupiedSlots)
        {
            Die3D die = _dice[dieIndex];
            double finishMilliseconds = NoDuration;

            if (die.Location == DiceLocation.Rack)
            {
                DiceSlot slot = DiceLanding.Choose(occupiedSlots, _random.NextDouble);
                DieMotion motion = CreateGlide(slot, DiceLocation.Table, NoDuration);

                occupiedSlots.Add(slot);
                motion.YawDegrees = NextYaw();
                die.Begin(motion);
                finishMilliseconds = motion.FinishMilliseconds;
            }

            return finishMilliseconds;
        }

        private double Throw(int dieIndex, List<DiceSlot> landedSlots)
        {
            DiceSlot slot = DiceLanding.Choose(landedSlots, _random.NextDouble);
            int tumbleTurns = MinTumbleTurns + _random.Next(ExtraTumbleTurns);
            var motion = new DieMotion
            {
                IsThrow = true,
                End = slot,
                Location = DiceLocation.Table,
                YawDegrees = NextYaw(),
                Hand = new DiceSlot(NextSpread(), HandDistance + NextSpread()),
                TumbleAxis = CreateTumbleAxis(),
                TumbleDegrees = tumbleTurns * FullTurnDegrees,
                DelayMilliseconds = NoDuration,
                DurationMilliseconds = ThrowMilliseconds
            };

            landedSlots.Add(slot);
            _dice[dieIndex].Begin(motion);

            return motion.FinishMilliseconds;
        }

        private double NextYaw()
        {
            return _random.NextDouble() * FullTurnDegrees;
        }

        private double NextSpread()
        {
            return (_random.NextDouble() - Half) * HandSpread;
        }

        private Vector3D CreateTumbleAxis()
        {
            return new Vector3D(_random.NextDouble() - Half, _random.NextDouble(), _random.NextDouble() - Half);
        }

        private void Play(double finishMilliseconds)
        {
            if (finishMilliseconds > NoDuration)
            {
                _animation.Play(TimeSpan.FromMilliseconds(finishMilliseconds), ShowFrame, Land);
            }
        }

        private void ShowFrame(TimeSpan elapsed)
        {
            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                if (_dice[dieIndex].IsMoving)
                {
                    _dice[dieIndex].Advance(elapsed.TotalMilliseconds);
                }
            }
        }

        private void Land()
        {
            for (var dieIndex = 0; dieIndex < HeldDiceSelection.DiceCount; dieIndex++)
            {
                _dice[dieIndex].Settle();
            }
        }

        private void HandleViewportClick(object sender, MouseButtonEventArgs e)
        {
            HitTestResult hit = VisualTreeHelper.HitTest(_viewport, e.GetPosition(_viewport));
            var meshHit = hit as RayMeshGeometry3DHitTestResult;

            if (meshHit != null && _dieIndexByVisual.TryGetValue(meshHit.VisualHit, out int dieIndex))
            {
                DieClicked?.Invoke(dieIndex);
            }
        }
    }
}
