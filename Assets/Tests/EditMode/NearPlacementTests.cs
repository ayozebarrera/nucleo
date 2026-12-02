using Nucleo.Gameplay;
using NUnit.Framework;

namespace Nucleo.Tests.EditMode
{
    /// <summary>The near layer's placement rule (Assets/Nucleo/Scripts/Gameplay/NearPlacement.cs): dark foreground
    /// silhouettes never cover the cells where the giant and the enemies move.</summary>
    public sealed class NearPlacementTests
    {
        const int W = 40, H = 12, Floor = 3;

        // rock up to the floor line everywhere; optionally a raised block (a stump) and a solid wall on the left
        static System.Func<int, int, bool> Room(int stumpFrom = -1, int stumpTo = -1, int stumpTop = 0, int wallTo = -1) =>
            (x, y) => x < 0 || y < 0 || x >= W || y >= H || y < Floor || x <= wallTo || (x >= stumpFrom && x <= stumpTo && y < stumpTop);

        [Test]
        public void PlaneHeight_AtThePlayPlane_IsItself()
        {
            // Arrange / Act
            float y = CameraFraming.WorldYAppearingAt(4f, 0f, 8f);

            // Assert
            Assert.AreEqual(4f, y, 1e-4f);
        }

        [Test]
        public void FlatFloor_NearSilhouetteTop_ShowsOnTheFloorLine()
        {
            // Arrange
            var rock = Room();

            // Act
            float top = NearPlacement.TopLimit(rock, W, H, 18f, 22f, -5f, -5f, 0f);

            // Assert: its top shows exactly on the floor line, seen with the camera framing the giant on that floor
            float camY = CameraFraming.ClampY(Floor + CameraFraming.Lift, H);
            Assert.AreEqual(CameraFraming.WorldYAppearingAt(Floor, -5f, camY), top, 1e-3f);
        }

        [Test]
        public void RaisedBlock_NearSilhouetteInFrontOfIt_IsLimitedByTheLowerFloorAround()
        {
            // Arrange: B2's stump (x 17-20, top y 5) on a floor at y 3; the old rule stood the rock on the stump top
            var rock = Room(17, 20, 5);

            // Act
            float top = NearPlacement.TopLimit(rock, W, H, 17f, 21f, -5f, -5f, 0f);

            // Assert: it may not rise above the floor the giant walks on next to the stump (the old rule allowed the
            // stump top, y 5)
            float camY = CameraFraming.ClampY(Floor + CameraFraming.Lift, H);
            Assert.AreEqual(CameraFraming.WorldYAppearingAt(Floor, -5f, camY), top, 1e-3f);
            Assert.Less(top, 5f);
        }

        [Test]
        public void DeepShape_ItsFarSideCloserToThePlane_LowersTheLimit()
        {
            // Arrange
            var rock = Room();

            // Act
            float thin = NearPlacement.TopLimit(rock, W, H, 18f, 22f, -5f, -5f, 0f);
            float deep = NearPlacement.TopLimit(rock, W, H, 18f, 22f, -7f, -2f, 0f);

            // Assert
            Assert.Less(deep, thin);
        }

        [Test]
        public void SolidWall_NearSilhouetteInFrontOfIt_HasNoLimit()
        {
            // Arrange: columns 0-9 are rock from bottom to top (the room's edge)
            var rock = Room(wallTo: 9);

            // Act
            float top = NearPlacement.TopLimit(rock, W, H, 1f, 3f, -4f, -4f, 0f);

            // Assert
            Assert.AreEqual(float.PositiveInfinity, top);
        }

        [Test]
        public void Pit_NearSilhouetteOverIt_IsLimitedByThePitBottom()
        {
            // Arrange: an open pit x 20-23 down to y 0
            System.Func<int, int, bool> rock = (x, y) => Room()(x, y) && !(x >= 20 && x <= 23);

            // Act
            float top = NearPlacement.TopLimit(rock, W, H, 20f, 23f, -5f, -5f, 0f);

            // Assert: limited by the pit's floor line (y 0), not by the street around it
            float camY = CameraFraming.ClampY(0f + CameraFraming.Lift, H);
            Assert.AreEqual(CameraFraming.WorldYAppearingAt(0f, -5f, camY), top, 1e-3f);
            Assert.Less(top, Floor);
        }
    }
}
