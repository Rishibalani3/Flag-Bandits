using UnityEngine;
using FlagBandits.Network;

namespace FlagBandits.Vehicles
{
    /// <summary>
    /// Arcade driving without a Rigidbody: box casts stop the buggy at walls, four rays keep it on the ground,
    /// and in the air it follows a plain ballistic curve. The transform's origin is on the ground between the wheels.
    /// </summary>
    public class VehicleMotor
    {
        private const float Skin = 0.05f;
        private const float WheelBase = 2.6f;
        private const float TrackWidth = 1.8f;
        private const float RayLift = 0.6f;
        private const float GroundTolerance = 0.05f;
        private const float MaxPushPerStep = 0.5f;
        private const float HeadOnImpact = 0.7f;
        private const float AirLevelingSpeed = 1.5f;
        private const float MinRampRise = 0.5f; // m/s upwards
        private const float FullTurn = 360f;

        private readonly VehicleSettings settings;
        private readonly Transform body;
        private readonly BoxCollider box;
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly Collider[] overlaps = new Collider[24];
        private readonly float walkableNormalY;

        private float yaw;
        private float pitch;
        private float roll;
        private Vector3 airVelocity;
        private float spinSeconds;
        private float spinTimeLeft;
        private float spinHeading; // where it slides while the body turns

        public float Speed { get; private set; }
        public bool IsGrounded { get; private set; } = true;

        public VehicleMotor(VehicleSettings vehicleSettings, Transform vehicleBody, BoxCollider vehicleBox)
        {
            settings = vehicleSettings;
            body = vehicleBody;
            box = vehicleBox;
            walkableNormalY = Mathf.Cos((settings.maxSlope + 1f) * Mathf.Deg2Rad);
            Stop();
        }

        /// <summary>Standing still, taking over from wherever the transform is now.</summary>
        public void Stop()
        {
            Vector3 angles = body.eulerAngles;
            yaw = angles.y;
            pitch = Mathf.DeltaAngle(0f, angles.x);
            roll = Mathf.DeltaAngle(0f, angles.z);
            Speed = 0f;
            airVelocity = Vector3.zero;
            IsGrounded = true;
            spinTimeLeft = 0f;
        }

        /// <summary>One full turn in this time while sliding straight on. Nobody can steer or brake meanwhile.</summary>
        public void SpinOut(float seconds)
        {
            if (!IsGrounded || spinTimeLeft > 0f) return;
            spinSeconds = spinTimeLeft = seconds;
            spinHeading = yaw;
        }

        /// <summary>
        /// Carries on from wherever the transform is now, already rolling at this speed. In the air it goes on
        /// rising or falling at verticalSpeed instead of starting a new jump.
        /// </summary>
        public void TakeOver(float speed, float verticalSpeed)
        {
            Stop();
            Speed = speed;
            Physics.SyncTransforms();
            IsGrounded = TrySampleAxle(body.position, 1f, settings.maxStep, out _, out _) || TrySampleAxle(body.position, -1f, settings.maxStep, out _, out _);
            if (!IsGrounded) airVelocity = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * speed + Vector3.up * verticalSpeed;
        }

        /// <summary>Throws the buggy straight up. It keeps its speed over the ground.</summary>
        public void Launch(float upSpeed)
        {
            if (IsGrounded) airVelocity = GetRotation() * Vector3.forward * Speed;
            airVelocity.y = upSpeed;
            IsGrounded = false;
        }

        /// <summary>Raises the forward speed at once. Does nothing in the air.</summary>
        public void Boost(float boostSpeed)
        {
            if (IsGrounded) Speed = Mathf.Max(Speed, boostSpeed);
        }

        /// <summary>Advances one network tick. Throttle and steer go from -1 to 1.</summary>
        public void Step(float throttle, float steer, float topSpeed, float deltaTime)
        {
            Physics.SyncTransforms();
            Vector3 position = body.position;

            if (spinTimeLeft > 0f)
            {
                spinTimeLeft = Mathf.Max(0f, spinTimeLeft - deltaTime);
                yaw = spinHeading + FullTurn * (1f - spinTimeLeft / spinSeconds);
                throttle = steer = 0f;
            }

            if (IsGrounded)
            {
                UpdateSpeed(throttle, topSpeed, deltaTime);
                float grip = Mathf.Clamp01(Mathf.Abs(Speed) / Mathf.Max(0.1f, settings.fullTurnSpeed));
                yaw += steer * settings.turnRate * grip * Mathf.Sign(Speed) * deltaTime;
            }
            else
            {
                airVelocity.y += settings.gravity * deltaTime;
                pitch = Mathf.Lerp(pitch, 0f, AirLevelingSpeed * deltaTime);
                roll = Mathf.Lerp(roll, 0f, AirLevelingSpeed * deltaTime);
            }

            Quaternion heading = spinTimeLeft > 0f ? Quaternion.Euler(pitch, spinHeading, roll) : GetRotation();
            Vector3 velocity = IsGrounded ? heading * Vector3.forward * Speed : airVelocity;
            position = Move(position, velocity * deltaTime);
            position = PushOutOfWalls(position);
            position = FollowGround(position, velocity, deltaTime);
            body.SetPositionAndRotation(position, GetRotation());
        }

        // Unity's positive X rotation points the nose down.
        private Quaternion GetRotation() => Quaternion.Euler(pitch, yaw, roll);

        private void UpdateSpeed(float throttle, float topSpeed, float deltaTime)
        {
            bool isBraking = throttle * Speed < 0f;
            float target;
            float change;
            if (Mathf.Abs(throttle) < 0.05f)
            {
                target = 0f;
                change = settings.coastDrag;
            }
            else
            {
                target = throttle > 0f ? throttle * topSpeed : throttle * settings.reverseSpeed;
                change = isBraking ? settings.brake : settings.acceleration;
            }

            if (Mathf.Abs(Speed) > Mathf.Abs(target) && !isBraking) change = Mathf.Max(change, settings.coastDrag);
            Speed = Mathf.MoveTowards(Speed, target, change * deltaTime);
        }

        // Two rounds: up to the first wall, then along it.
        private Vector3 Move(Vector3 position, Vector3 step)
        {
            for (int round = 0; round < 2; round++)
            {
                float length = step.magnitude;
                if (length < 0.0001f) return position;

                Vector3 direction = step / length;
                if (!TryFindWall(position, direction, length + Skin, out RaycastHit wall)) return position + step;

                float free = Mathf.Max(0f, wall.distance - Skin);
                position += direction * free;

                Vector3 normal = new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
                step = direction * (length - free);
                step -= normal * Mathf.Min(0f, Vector3.Dot(step, normal));
                HitWall(-Vector3.Dot(direction, normal), normal);
            }
            return position;
        }

        // "into" is 1 for a head-on crash and 0 for a scrape.
        private void HitWall(float into, Vector3 normal)
        {
            Speed = into > HeadOnImpact ? 0f : Speed * (1f - 0.5f * into * into);
            if (!IsGrounded) airVelocity -= normal * Mathf.Min(0f, Vector3.Dot(airVelocity, normal));
        }

        private bool TryFindWall(Vector3 position, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default;
            Quaternion rotation = GetRotation();
            int count = Physics.BoxCastNonAlloc(position + rotation * box.center, box.size * 0.5f, direction, hits, rotation, distance, ~0, QueryTriggerInteraction.Collide);

            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                // Distance 0 = already touching. PushOutOfWalls deals with those.
                if (hits[i].distance <= 0f || hits[i].distance >= best) continue;
                if (hits[i].normal.y >= walkableNormalY || Vector3.Dot(hits[i].normal, direction) >= 0f) continue;
                if (!IsObstacle(hits[i].collider)) continue;
                best = hits[i].distance;
                nearest = hits[i];
            }
            return best < float.MaxValue;
        }

        private Vector3 PushOutOfWalls(Vector3 position)
        {
            Quaternion rotation = GetRotation();
            int count = Physics.OverlapBoxNonAlloc(position + rotation * box.center, box.size * 0.5f, overlaps, rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (!IsObstacle(other)) continue;
                if (!Physics.ComputePenetration(box, position, rotation, other, other.transform.position, other.transform.rotation, out Vector3 direction, out float distance)) continue;
                if (direction.y >= walkableNormalY) continue;

                direction.y = 0f;
                position += direction.normalized * Mathf.Min(distance, MaxPushPerStep);
            }
            return position;
        }

        private bool IsObstacle(Collider other)
        {
            if (other.transform.root == body) return false;
            if (other.isTrigger) return other.TryGetComponent<VehicleBlocker>(out _);
            return other.GetComponentInParent<NetworkPlayer>() == null;
        }

        private Vector3 FollowGround(Vector3 position, Vector3 velocity, float deltaTime)
        {
            // Where the buggy would be if the ground ended here.
            float fallingY = position.y + (IsGrounded ? 0.5f * settings.gravity * deltaTime * deltaTime : 0f);

            bool isRising = !IsGrounded && velocity.y > 0f;
            float reach = IsGrounded ? settings.maxStep : 0f;
            float frontY = 0f, rearY = 0f, frontTilt = 0f, rearTilt = 0f;
            bool front = false, rear = false;
            if (!isRising)
            {
                front = TrySampleAxle(position, 1f, reach, out frontY, out frontTilt);
                rear = TrySampleAxle(position, -1f, reach, out rearY, out rearTilt);
            }

            if (!front && !rear) return TakeOff(position, velocity);

            // On a ramp the jump starts when the front wheels leave the edge. The jump distances in the map spec
            // count from there.
            bool isLeavingRamp = IsGrounded && !front && velocity.y > MinRampRise && Speed > settings.fullTurnSpeed;
            if (isLeavingRamp) return TakeOff(position, velocity);

            float slope = -Mathf.Tan(pitch * Mathf.Deg2Rad);
            float newPitch = pitch;
            float groundY;
            if (front && rear)
            {
                newPitch = -Mathf.Atan2(frontY - rearY, WheelBase) * Mathf.Rad2Deg;
                groundY = (frontY + rearY) * 0.5f;
            }
            else
            {
                // One axle hangs over an edge: keep the angle and stand on the other one.
                groundY = front ? frontY - slope * WheelBase * 0.5f : rearY + slope * WheelBase * 0.5f;
            }

            // The ground falls away faster than gravity pulls: that is a jump.
            if (IsGrounded && groundY < fallingY - GroundTolerance && Speed > settings.fullTurnSpeed) return TakeOff(position, velocity);

            if (!IsGrounded) Speed = Vector3.Dot(new Vector3(airVelocity.x, 0f, airVelocity.z), Quaternion.Euler(0f, yaw, 0f) * Vector3.forward);
            pitch = newPitch;
            float tilt = front && rear ? (frontTilt + rearTilt) * 0.5f : front ? frontTilt : rearTilt;
            roll = Mathf.Atan2(tilt, TrackWidth) * Mathf.Rad2Deg;
            IsGrounded = true;
            airVelocity = Vector3.zero;
            position.y = groundY;
            return position;
        }

        private Vector3 TakeOff(Vector3 position, Vector3 velocity)
        {
            if (IsGrounded) airVelocity = velocity;
            IsGrounded = false;
            return position;
        }

        /// <summary>Ground height under one axle. tilt is how much higher the right wheel stands than the left one.</summary>
        private bool TrySampleAxle(Vector3 position, float side, float reach, out float height, out float tilt)
        {
            float z = side * WheelBase * 0.5f;
            bool left = TrySampleWheel(position, new Vector3(-TrackWidth * 0.5f, 0f, z), reach, out float leftY);
            bool right = TrySampleWheel(position, new Vector3(TrackWidth * 0.5f, 0f, z), reach, out float rightY);
            height = left && right ? (leftY + rightY) * 0.5f : left ? leftY : rightY;
            tilt = left && right ? rightY - leftY : 0f;
            return left || right;
        }

        private bool TrySampleWheel(Vector3 position, Vector3 wheel, float reach, out float height)
        {
            height = 0f;
            Vector3 origin = position + GetRotation() * wheel + Vector3.up * RayLift;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, RayLift + reach, ~0, QueryTriggerInteraction.Ignore);

            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= best || hits[i].normal.y < walkableNormalY) continue;
                if (hits[i].collider.transform.root == body) continue;
                if (hits[i].collider.GetComponentInParent<NetworkPlayer>() != null) continue;
                if (hits[i].collider.GetComponentInParent<NetworkBuggy>() != null) continue;
                best = hits[i].distance;
                height = hits[i].point.y;
            }
            return best < float.MaxValue;
        }
    }
}
