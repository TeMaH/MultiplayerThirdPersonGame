using UnityEngine;

namespace Game.Bots
{
    /// <summary>
    /// Pure math that turns world directions into the input the template expects.
    /// </summary>
    public static class BotMath
    {
        #region Constants

        private const float k_Epsilon = 1e-6f;

        #endregion

        #region Public Methods

        /// <summary>
        /// Converts a world direction into camera-relative move input: y is forward, x is right.
        /// The vertical part of both vectors is ignored. Returns zero for a zero direction.
        /// </summary>
        public static Vector2 WorldToMoveInput(Vector3 worldDirection, Vector3 cameraForward)
        {
            Vector3 direction = Flatten(worldDirection);
            Vector3 forward = Flatten(cameraForward);
            if (direction.sqrMagnitude < k_Epsilon || forward.sqrMagnitude < k_Epsilon)
            {
                return Vector2.zero;
            }

            direction.Normalize();
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)), 1f);
        }

        /// <summary>
        /// Horizontal angle in degrees from <paramref name="from"/> to <paramref name="to"/>.
        /// Positive means <paramref name="to"/> is to the right (clockwise seen from above).
        /// </summary>
        public static float YawError(Vector3 from, Vector3 to)
        {
            Vector3 a = Flatten(from);
            Vector3 b = Flatten(to);
            if (a.sqrMagnitude < k_Epsilon || b.sqrMagnitude < k_Epsilon)
            {
                return 0f;
            }

            return Vector3.SignedAngle(a, b, Vector3.up);
        }

        /// <summary>
        /// Vertical angle in degrees from <paramref name="from"/> to <paramref name="to"/>.
        /// Positive means <paramref name="to"/> points higher.
        /// </summary>
        public static float PitchError(Vector3 from, Vector3 to)
        {
            return Elevation(to) - Elevation(from);
        }

        /// <summary>
        /// Look input that turns the camera towards the target: x turns right, y turns up.
        /// Each axis is a part (<paramref name="gain"/>) of its error, clamped to <paramref name="maxStep"/>,
        /// and zero inside <paramref name="deadZone"/>.
        /// </summary>
        public static Vector2 LookDelta(float yawError, float pitchError, float gain, float maxStep, float deadZone)
        {
            return new Vector2(Step(yawError, gain, maxStep, deadZone), Step(pitchError, gain, maxStep, deadZone));
        }

        /// <summary>Returns the vector with its vertical part removed.</summary>
        public static Vector3 Flatten(Vector3 vector) => new Vector3(vector.x, 0f, vector.z);

        /// <summary>Returns the flat vector pointing to the right of a flat forward vector.</summary>
        public static Vector3 RightOf(Vector3 forward) => Vector3.Cross(Vector3.up, Flatten(forward)).normalized;

        #endregion

        #region Private Methods

        private static float Elevation(Vector3 vector)
        {
            if (vector.sqrMagnitude < k_Epsilon)
            {
                return 0f;
            }

            return Mathf.Asin(Mathf.Clamp(vector.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        private static float Step(float error, float gain, float maxStep, float deadZone)
        {
            if (Mathf.Abs(error) < deadZone)
            {
                return 0f;
            }

            return Mathf.Clamp(error * gain, -maxStep, maxStep);
        }

        #endregion
    }
}
