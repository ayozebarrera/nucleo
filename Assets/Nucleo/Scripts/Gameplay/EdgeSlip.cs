using System;

namespace Nucleo.Gameplay
{
    /// <summary>
    /// Ledges (roadmap 0h, F6 "el gólem flota sobre el hueco"): the giant's body box is 1.3 m wide and the drawn lip of a
    /// ledge is rounded about 0.3 m in from the collision cell, so before this a slow walk into a pit left him standing in
    /// the air, held by the corner of his box. A grounded giant whose centre is within the inset of a drop slides off
    /// toward it. Pure logic over a ground probe, so it can be tested on a room's own colliders.
    /// </summary>
    public static class EdgeSlip
    {
        /// <summary>The side (-1 left, +1 right) a grounded body at <paramref name="x"/> should slide off, or 0 to stay.
        /// <paramref name="groundAt"/> tells whether there is ground (or a step) under a world x at the feet. The body
        /// slides when there is ground on one side of its centre within <paramref name="inset"/> and none on the other
        /// (unless its far edge, <paramref name="halfWidth"/>, already rests on ground past a gap narrower than the body),
        /// and when only one corner of its box still rests on ground.</summary>
        public static int Side(Func<float, bool> groundAt, float x, float inset, float halfWidth)
        {
            if (groundAt == null || inset <= 0f) return 0;
            bool left = groundAt(x - inset), right = groundAt(x + inset);
            if (left && right) return 0;
            if (left != right)
            {
                int open = right ? -1 : 1;
                return groundAt(x + open * halfWidth) ? 0 : open;
            }
            // Nothing under the middle of the body: held by one corner of the box (slide away from it) or bridging a gap.
            bool farLeft = groundAt(x - halfWidth), farRight = groundAt(x + halfWidth);
            return farLeft == farRight ? 0 : farLeft ? 1 : -1;
        }

        /// <summary>Horizontal slide this step: <paramref name="side"/> at <paramref name="speed"/>, none while the player
        /// pushes back toward the ledge (<paramref name="move"/> against the side), so a step back onto it is never slowed.
        /// Any push back counts, however light: <paramref name="move"/> comes past the stick's dead zone
        /// (<see cref="StickInput.Shape"/>), so a tilted stick holds the golem exactly like a held key (1.0.x patch: a
        /// stick tilted less than 0.3 used to let him slide off while the motor walked him back at a crawl).</summary>
        public static float Step(int side, float move, float speed, float dt) =>
            side == 0 || move * side < -HoldEpsilon ? 0f : side * speed * dt;

        /// <summary>The smallest push back that holds (a float's rounding, not a dead zone: that is the stick's).</summary>
        public const float HoldEpsilon = 1e-3f;
    }
}
