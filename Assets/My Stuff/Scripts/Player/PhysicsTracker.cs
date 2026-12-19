namespace FoxheadDev.GestureDetection
{
	using System.Collections;
	using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using UnityEngine;

	//This is not a system that I created fully, but I have augmented it a lot to be specifically for gestures
	//The OG source is from https://github.com/Unity-Technologies/SuperScience/tree/main/Runtime/PhysicsTracker
	//They have a ton of good stuff for VR besides this as well.
	public class PhysicsTracker
	{
		public Transform TrackedTransform { get; private set; }
		public Transform MainBodyTransform { get; private set; }

        //The SwirlBase is the eqivalent of WandBase
        public Transform SwirlBaseTransform { get; private set; }
        public bool LeftHanded = false;

        #region Constructors + Setters
        public PhysicsTracker(Transform tracked)
        {
            TrackedTransform = tracked;


            swirlPoints = new Vector3[maxSwirlPointCount];
        }
        public void SetMainBody(Transform mainBody)
        {
            MainBodyTransform = mainBody;
        }
        public void SetSwirlBase(Transform swirlBase)
        {
            SwirlBaseTransform = swirlBase;
        }
        #endregion

        #region Constants
        /// <summary>
        /// The time period that the physics values are averaged over
        /// </summary>
        const float k_Period = 0.125f;

        /// <summary>
        /// The number of discrete steps to store physics samples in
        /// </summary>
        const int k_Steps = 4;

        /// <summary>
        /// The time period stored within a single step sample
        /// </summary>
        const float k_SamplePeriod = k_Period / k_Steps;

        /// <summary>
        /// Weight to use for the most recent physics sample, when doing prediction
        /// </summary>
        const float k_NewSampleWeight = 2.0f;
        const float k_AdditiveWeight = k_NewSampleWeight - 1.0f;

        /// <summary>
        /// If we are doing prediction, the time period we average over is stretched out
        /// to simulate having more data than we've actually recorded
        /// </summary>
        const float k_PredictedPeriod = k_Period + k_SamplePeriod * k_AdditiveWeight;

        /// <summary>
        /// We need to keep one extra sample in our sample buffer to have a smooth transition
        /// when dropping one sample for another
        /// </summary>
        const int k_SampleLength = k_Steps + 1;

        /// <summary>
        /// Minimum distance we'll update our active direction for
        /// This value is 1mm as most VR hardware is designed to be sub-millimeter
        /// </summary>
        const float k_MinOffset = 0.001f;

        /// <summary>
        /// Minimum angle needed to actually record angular velocity.
        /// Too small a value results in wildly flailing angular axis at low velocities
        /// </summary>
        const float k_MinAngle = 0.5f;

        /// <summary>
        /// The minimum length a vector can have and still give sensible results
        /// </summary>
        const float k_MinLength = 0.00001f; 
        #endregion
        #region Code Variables
        /// <summary>
        /// Stores one sample of tracked physics data
        /// </summary>
        struct Sample
        {
            public float distance;
            public float angle;

            public Vector3 offset;
            public Vector3 axisOffset;

            public float speed;
            public float angularSpeed;

            public float time;

            /// <summary>
            /// Helper function used to combine all the tracked samples up
            /// </summary>
            /// <param name="other">A sample to combine with</param>
            /// <param name="scalar">How much to scale the other sample's values</param>
            /// <param name="directionAnchor">A direction that informs which way the offset values should be pointing</param>
            /// <param name="axisAnchor">A direction that informs which way the axis values should be pointing</param>
            public void Accumulate(ref Sample other, float scalar, Vector3 directionAnchor, Vector3 axisAnchor)
            {
                distance += other.distance * scalar;
                angle += other.angle * scalar;

                // Ideally the offset vectors would be normalized for the dot product, but in practice we don't really need to
                offset += other.offset * Vector3.Dot(directionAnchor, other.offset) * scalar;
                axisOffset += other.axisOffset * Vector3.Dot(axisAnchor, other.axisOffset) * scalar;
                time += other.time * scalar;

                // We want the oldest speed for acceleration integration
                // We do a lerp so that as the oldest sample fades out, we smooth switch to the next sample 
                speed = Mathf.Lerp(speed, other.speed, scalar);
                angularSpeed = Mathf.Lerp(angularSpeed, other.angularSpeed, scalar);
            }
        }

        // We store all the sampled frame data in a circular array for tightest packing 
        // We don't need to store the 'end' index in our array, as when we reset we always
        // make sure the frame time in that reset sample is the maximum we need
        int m_CurrentSampleIndex = -1;
        Sample[] m_Samples = new Sample[k_SampleLength];

        // Previous-frame history for integrating velocity
        Vector3 m_LastOffsetPosition = Vector3.zero;
        Vector3 m_LastBodyOffsetPosition = Vector3.zero;
        Vector3 m_LastDirectionPosition = Vector3.zero;
        Quaternion m_LastRotation = Quaternion.identity;
		#endregion
		#region Output
		// Output data
        //This is the direction out of the palm. This way it will work either hand its used on. You can call the same property without having to check yourself.

		public float Speed { get; private set; }
        public float AccelerationStrength { get; private set; } // This value can be negative, for deceleration
        /// <summary>
        /// The direction the object is currently moving. This is a normalized vector
        /// </summary>
        public Vector3 Direction { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 NonSmoothed_Velocity { get; private set; }
        //This is a read-only value for how the hand is moving in reference to itself
        //This is what most things will be checked against, since we want to know what direction the hand is moving
        //This is a better replacement for the DotProdX Y and Z from the previous versions.
        public Vector3 SelfSpaceVelocity => LeftHanded ? TrackedTransform.InverseTransformVector(Velocity.InvertX()) : TrackedTransform.InverseTransformVector(Velocity);
        public Vector3 NonSmoothed_SelfSpaceVelocity => TrackedTransform.InverseTransformVector(NonSmoothed_Velocity);
        //This is how the hand is moving in reference to the head. This can give us a sense of left and right depending on which direction the player is looking
        //This does fail if you try to perform the actions on a different side than in front of you, but that kinda makes sense tbh
        public Vector3 ViewSpaceVelocity => Camera.main.transform.InverseTransformVector(Velocity);
        public Vector3 NonSmoothed_ViewSpaceVelocity => Camera.main.transform.InverseTransformVector(NonSmoothed_Velocity);

        //How is the Velocity of the hand changing over time.
        public Vector3 Acceleration { get; private set; }

        //Essentially the magnitude of the AngularVelocity
        public float AngularSpeed { get; private set; }
        //The axis we are rotating around
        public Vector3 AngularAxis { get; private set; }
        public Vector3 AngularVelocity { get; private set; }
        //This is the velocity of the tips of the fingers. This is used for detecting flicking.
        public Vector3 SelfSpaceAngularVelocity { get => LeftHanded ? TrackedTransform.InverseTransformDirection(AngularVelocity.InvertY()) : TrackedTransform.InverseTransformDirection(AngularVelocity); }
        public Vector3 ViewSpaceAngularVelocity { get => Camera.main.transform.InverseTransformDirection(AngularVelocity); }
        public float AngularAccelerationStrength { get; private set; } // This value can be negative, for deceleration
        public Vector3 AngularAcceleration { get; private set; } 
        #endregion

        //This method should be called when the trackers are initialized
        /// <summary>
        /// Sets the PhysicsTracker to a 'known' linear state
        /// </summary>
        /// <param name="currentPosition">The position in space the PhysicsTracker should start sampling from</param>
        /// <param name="currentRotation">The rotation in space the PhysicsTracker should start sampling from</param>
        /// <param name="currentVelocity">Any predefined motion the PhysicsTracker should take into account for smoothing</param>
        /// <param name="currentAngularVelocity">Any predefined rotation the PhysicsTracker should take into account for smoothing</param>
        public void Reset(Vector3 currentPosition, Quaternion currentRotation, Vector3 currentVelocity, Vector3 currentAngularVelocity)
		{
			// Reset history values
			m_LastOffsetPosition = currentPosition;
			m_LastDirectionPosition = currentPosition;
			m_LastRotation = currentRotation;

			// Then get new 'current' values based on this new history
			Speed = currentVelocity.magnitude;
			Direction = currentVelocity.normalized;
			Velocity = currentVelocity;
			AccelerationStrength = 0.0f;
			Acceleration = Vector3.zero;

			AngularSpeed = currentAngularVelocity.magnitude * Mathf.Rad2Deg;
			AngularAxis = currentAngularVelocity.normalized;
			AngularVelocity = currentAngularVelocity;

			m_CurrentSampleIndex = 0;
			m_Samples[0] = new Sample
			{
				distance = Speed * k_Period,
				offset = Velocity * k_Period,
				angle = AngularSpeed * k_Period,
				axisOffset = AngularAxis * k_Period,
				speed = Speed,
				angularSpeed = AngularSpeed,
				time = k_Period
			};


            ResetSwirl();


        }

		/// <summary>
		/// Takes in a new pose to determine new physics values
		/// </summary>
		/// <param name="newPosition">The up to date position of the physics tracker</param>
		/// <param name="newRotation">The up to date orientation of the physics tracker</param>
		/// <param name="timeSlice">How much time has passed since the last pose update</param>
		public void Update(float timeSlice)
		{
            if (!MainBodyTransform)
                return;

            #region Linear + Angular Velocities
            Vector3 newPosition = TrackedTransform.position;
            Quaternion newRotation = TrackedTransform.rotation;

            // Automatically reset, if we have not done so initially
            if (m_CurrentSampleIndex == -1)
            {
                Reset(newPosition, newRotation, Vector3.zero, Vector3.zero);
                return;
            }

            if (timeSlice <= 0.0f)
            {
                return;
            }

            // First get single-frame offset data that we will then feed into our smoothing and prediction steps
            // We use different techniques that are well suited for direction and 'speed', and then recombine to velocity later
            var currentOffset = (newPosition - m_LastOffsetPosition) - (MainBodyTransform.position - m_LastBodyOffsetPosition);
            var currentDistance = currentOffset.magnitude;

            m_LastBodyOffsetPosition = MainBodyTransform.position;
            m_LastOffsetPosition = newPosition;

            var activeDirection = newPosition - m_LastDirectionPosition;

            // We skip extremely small deltas and wait for more reliable changes in direction
            if (activeDirection.magnitude < k_MinOffset)
            {
                activeDirection = Direction;
            }
            else
            {
                activeDirection.Normalize();
                m_LastDirectionPosition = newPosition;
            }

            // Update angular data in the same fashion
            var rotationOffset = newRotation * Quaternion.Inverse(m_LastRotation);
            rotationOffset.ToAngleAxis(out var currentAngle, out var activeAxis);

            // Extremely small deltas make for a wildly unpredictable axis
            if (currentAngle < k_MinAngle)
            {
                currentAngle = 0.0f;
                activeAxis = AngularAxis;
            }
            else
            {
                m_LastRotation = newRotation;
            }

            // We let strong rotations have more of an effect on the axis of rotation than weak ones
            var axisDistance = 1.0f + currentAngle / 90.0f;

            // Add new data to the current sample
            m_Samples[m_CurrentSampleIndex].distance += currentDistance;
            m_Samples[m_CurrentSampleIndex].offset += currentOffset;
            m_Samples[m_CurrentSampleIndex].angle += currentAngle;
            m_Samples[m_CurrentSampleIndex].time += timeSlice;

            // The axis can flip direction, which during this accumulation step can result in values getting small and unpredictable
            // We manually make sure the axis are always adding direction, instead of taking away
            if (Vector3.Dot(activeAxis, m_Samples[m_CurrentSampleIndex].axisOffset) < 0)
            {
                m_Samples[m_CurrentSampleIndex].axisOffset += -activeAxis * axisDistance;
            }
            else
            {
                m_Samples[m_CurrentSampleIndex].axisOffset += activeAxis * axisDistance;
            }

            // Accumulate and generate our new smooth, predicted physics values
            var combinedSample = new Sample();
            var sampleIndex = m_CurrentSampleIndex;

            while (combinedSample.time < k_Period)
            {
                var overTimeScalar = Mathf.Clamp01((k_Period - combinedSample.time) / m_Samples[sampleIndex].time);

                combinedSample.Accumulate(ref m_Samples[sampleIndex], overTimeScalar, activeDirection, activeAxis);
                sampleIndex = (sampleIndex + 1) % k_SampleLength;
            }

            var oldestSpeed = combinedSample.speed;
            var oldestAngularSpeed = combinedSample.angularSpeed;

            // Another accumulation step to weight the most recent values stronger for prediction
            sampleIndex = m_CurrentSampleIndex;
            while (combinedSample.time < k_PredictedPeriod)
            {
                var overTimeScalar = Mathf.Clamp01((k_PredictedPeriod - combinedSample.time) / m_Samples[sampleIndex].time);

                combinedSample.Accumulate(ref m_Samples[sampleIndex], overTimeScalar, activeDirection, activeAxis);
                sampleIndex = (sampleIndex + 1) % k_SampleLength;
            }

            // Our combo sample is ready to be used to generate physics output
            Speed = combinedSample.distance / k_PredictedPeriod;

            // Try to use the weighted combination of offsets. 
            if (combinedSample.offset.magnitude > k_MinLength)
            {
                Direction = combinedSample.offset.normalized;
            }
            else
            {
                var directionVsActive = Vector3.Dot(Direction, activeDirection);
                if (directionVsActive < 0.0f)
                {
                    directionVsActive = -directionVsActive;
                    Direction = -Direction;
                }

                Direction = Vector3.Lerp(activeDirection, Direction, directionVsActive).normalized;
            }


            NonSmoothed_Velocity = currentOffset / timeSlice;

            Velocity = Direction * Speed;

            AngularSpeed = combinedSample.angle / k_PredictedPeriod;

            // Try to use the weighted combination of angles
            // We do one additional smoothing step here - this data is simply noisier than position
            if (combinedSample.axisOffset.magnitude > k_MinLength)
            {
                activeAxis = combinedSample.axisOffset.normalized;
            }

            var axisVsActive = Vector3.Dot(AngularAxis, activeAxis);
            if (axisVsActive < 0.0f)
            {
                axisVsActive = -axisVsActive;
                AngularAxis = -AngularAxis;
            }

            AngularAxis = Vector3.Lerp(activeAxis, AngularAxis, axisVsActive).normalized;
            AngularVelocity = AngularAxis * AngularSpeed * Mathf.Deg2Rad;

            // We compare the newest and oldest velocity samples to get the new acceleration
            var speedDelta = Speed - oldestSpeed;
            var angularSpeedDelta = AngularSpeed - oldestAngularSpeed;

            AccelerationStrength = speedDelta / k_Period;
            Acceleration = AccelerationStrength * Direction;

            AngularAccelerationStrength = angularSpeedDelta / k_Period;
            AngularAcceleration = AngularAxis * AngularAccelerationStrength * Mathf.Deg2Rad;

            // If the current sample is full, clear out the oldest sample and make that the new current sample
            if (m_Samples[m_CurrentSampleIndex].time < k_SamplePeriod)
            {
                return;
            }

            // We record the last speed value before we switch to a new sample, for acceleration sampling
            m_Samples[m_CurrentSampleIndex].speed = Speed;
            m_Samples[m_CurrentSampleIndex].angularSpeed = AngularSpeed;
            m_CurrentSampleIndex = (m_CurrentSampleIndex - 1 + k_SampleLength) % k_SampleLength;
            m_Samples[m_CurrentSampleIndex] = new Sample();
            #endregion
            
            
            
            
            #region Swirling

            if(!SwirlBaseTransform)
                return;


            //This method returns false if it hasnt been long enough to calculate the swirl again. It is updating 50x a second.
            if (!RecordSwirlPoints(timeSlice))
                return;

            //If we did not return at this point then we know that we recorded a new point and to recalculate things

            CalculateSwirlMidpoint();

            float radius;
            Vector3 improvedSwirlMidpoint;

            if (!currentlySwirling)
            {
                //SwirlAngle = 0;
                //If we are not swirling, then we start checking based off of the start threshold
                currentlySwirling = CalculateSwirl(swirlBeginTolerance, out improvedSwirlMidpoint, out radius) && radius > minimumSwirlRadius;
            }
            else
            {
                //If we are currently swirling, we check based off of the end threshold
                currentlySwirling = CalculateSwirl(swirlEndTolerance, out improvedSwirlMidpoint, out radius) && radius > minimumSwirlRadius;
            }

            //Debug.Log($"Currently swirling: {currentlySwirling}, SwirlAngle: {SwirlAngle}, Radius: {radius}, Midpoint: {improvedSwirlMidpoint}");
            Debug.DrawLine(MainBodyTransform.TransformPoint(improvedSwirlMidpoint), SwirlBaseTransform.position, Color.red, 3);

            if (currentlySwirling)
            {
                currentSwirlMidpoint = improvedSwirlMidpoint;

                //This will add the value together of how far we are swirling. 
                //From: A vector pointing from the CurrentMidpoint (2D and in PlayerSpace) to the last recorded point (Player Space)
                //To: A vector pointing from the CurrentMidpoint (2D and in PlayerSpace) to the current position of the tracked transform (Player Space)
                //Axis: A normal that points from the base of the swirl (Base of wand, or behind hand | Player Space) to the CurrentMidpoint (2D and in PlayerSpace)

                //Positive Value: Clockwise
                //Negative Value: Counter clockwise
                SwirlAngle += Vector3.SignedAngle(lastSwirlPoint - currentSwirlMidpoint, swirlTipPlayerSpace - currentSwirlMidpoint, currentSwirlMidpoint - swirlBasePlayerSpace);


                //Debug.Log($"Swirl Angle: {SwirlAngle}");
            }

            //We record the last location recorded in lastPoint
            lastSwirlPoint = swirlPoints[swirlPointIndex];

            swirlPointIndex = (swirlPointIndex + 1) % maxSwirlPointCount;
            #endregion
        }

        #region Trying to do CIRCLES

        public void ResetSwirl()
        {
            currentlySwirling = false;
            SwirlAngle = 0;
            swirlPointIndex = 0;
            swirlPoints = new Vector3[maxSwirlPointCount];

            lastSwirlPoint = MainBodyTransform.InverseTransformPoint(TrackedTransform.position);
            currentSwirlMidpoint = lastSwirlPoint;
        }



        //The method of calculating circles or swirling will be very similar to how Lyneca does it for the Dire Wand.
        //A list of "rolling points" that are recorded at a rate determined by this physics tracker
        //We then calculate a midpoint and the angle of rotation around that midpoint


        //Are we currently in a swirling gesture?
        bool currentlySwirling = false;
        //A cumulative value of the time since the last swirl point was recorded. This is used to determine when to record a new point.
        float deltaTimeSinceLastSwirlPoint = 0f;
        //The array where we record the the location of the tracked transform, in player space, to determine swriling
        Vector3[] swirlPoints;
        //The last frames recorded swirl point, PlayerSpace
        Vector3 lastSwirlPoint;
        //The size of the array
        int maxSwirlPointCount = 30;
        //Where we are in teh array for recording the swirl points
        int swirlPointIndex = 0;

        //This is the midpoint before being projected to 2D, it is in PlayerSpace
        Vector3 currentSwirlMidpoint;

        //The minimum radius required for spinning something to be considered a swirl.
        float minimumSwirlRadius = 0.05f;

        //How many times do we loop over the values to determine a swirl
        int swirlLearnIterations = 10;

        float swirlLearnRate = 0.01f;

        //Both of these are the amount of error we allow when calculating a swirl. If the error is below the tolerance, we consider it a swirl. If it is above, we consider it not a swirl.
        float swirlBeginTolerance = 0.035f;
        float swirlEndTolerance = 0.045f;


        //This is the important one!
        //This is what we use to determine how far along a swirl we are
        public float SwirlAngle = 0f;

        //Idk if this will work??
        //I want to be able to have swirling in different directions mean different things. 
        public Vector3 SwirlNormalWorldSpace => MainBodyTransform.TransformPoint(currentSwirlMidpoint) - SwirlBaseTransform.position;

        Vector3 swirlTipPlayerSpace;
        Vector3 swirlBasePlayerSpace;
        
        bool RecordSwirlPoints(float deltaTime)
        {
            deltaTimeSinceLastSwirlPoint += deltaTime;

            if(deltaTimeSinceLastSwirlPoint >= 0.02f)
            {
                swirlTipPlayerSpace = MainBodyTransform.InverseTransformPoint(TrackedTransform.position);
                swirlBasePlayerSpace = MainBodyTransform.InverseTransformPoint(SwirlBaseTransform.position);

               

                //THEN update that value to the new one
                swirlPoints[swirlPointIndex] = swirlTipPlayerSpace;

                

                deltaTimeSinceLastSwirlPoint = 0f;

                

                return true;
            }

            return false;
        }

        bool CalculateSwirl(float tolerance, out Vector3 calculatedMidpoint, out float radius)
        {
            var points2D = ProjectSwirlTo2D(out Vector3 axisX, out Vector3 axisY);

            var midpoint2D = Vector2.zero;

            //The normal is a vector pointing from the SwirlBase to the currentSwirlMidpoint, which is in 3D Player Relative Space.
            var normal = MainBodyTransform.TransformPoint(currentSwirlMidpoint) - SwirlBaseTransform.position;

            

            for (int i = 0; i < points2D.Length; i++)
            {
                midpoint2D += points2D[i];
            }

            //We are calculating the midpoint in the 2D space.
            midpoint2D /= points2D.Length;

            float averageRadius = 0;
            for (int i = 0; i < points2D.Length; i++)
            {
                //We loop through the entire list of points (2D space) and average how far away from the Midpoint2D they are
                averageRadius += Vector2.Distance(points2D[i], midpoint2D);
            }
            
            averageRadius /= points2D.Length;

            float x = midpoint2D.x;
            float y = midpoint2D.y;
            float r = averageRadius;
            calculatedMidpoint = currentSwirlMidpoint + x * axisX + y * axisY;

            radius = r;


            for (int i = 0; i < swirlLearnIterations; i++)
            {
                calculatedMidpoint = currentSwirlMidpoint + x * axisX + y * axisY;
                var worldMidpoint = MainBodyTransform.TransformPoint(calculatedMidpoint);
                radius = r;

                float error = CalculateError(x, y, r, points2D);

                
                //If the calculated swirl error is less than the tolerance, we are moving in a good enough circle to consider it a swirl
                if (error < tolerance) return true;

                float dx = (CalculateError(x * 1.01f, y, r, points2D) - error) / (x * 1.01f - x);
                float dy = (CalculateError(x, y * 1.01f, r, points2D) - error) / (y * 1.01f - y);
                float dr = (CalculateError(x, y, r * 1.01f, points2D) - error) / (r * 1.01f - r);

                var nextTest = new Vector3(x, y, r) - new Vector3(dx, dy, dr) * swirlLearnRate;

                (x, y, r) = (nextTest.x, nextTest.y, nextTest.z);
            }

            //If we made it to this return statement, then the error value was higher than our allowed threshold, ergo we are not swirling in a good enough circle to consider
            return false;
        }
        void CalculateSwirlMidpoint()
        {
            //Cycles through the entire list of recorded points and then averages them to get a midpoint. 
            int activePointCount = swirlPoints.Count(p => p != Vector3.zero);

            Vector3 tempMidPoint = Vector3.zero;
            int numRecordedPoints = Mathf.Min(maxSwirlPointCount, activePointCount);

            int index = activePointCount == maxSwirlPointCount ? swirlPointIndex : 0;

            for (int i = 0; i < numRecordedPoints; i++)
            {
                tempMidPoint += swirlPoints[i];
            }

            currentSwirlMidpoint = tempMidPoint / numRecordedPoints;
        }

        //Compute the sum of squared distances from the points to the circle defined by (x, y, r)
        public float CalculateError(float x, float y, float r, Vector2[] points)
        {
            float error = 0;
            var center = new Vector2(x, y);

            for (var i = 0; i < points.Length; i++)
            {
                float perpDistance = (points[i] - center).magnitude - r;
                error += Mathf.Pow(perpDistance, 2);
            }

            return error;
        }
        //All positions used here are in PlayerSpace
        public Vector2[] ProjectSwirlTo2D(out Vector3 axisX, out Vector3 axisY)
        {
            int activePointCount = swirlPoints.Count(p => p != Vector3.zero);

            int numPoints = Mathf.Min(maxSwirlPointCount, activePointCount);
            var projected = new Vector2[numPoints];

            var normal = currentSwirlMidpoint - swirlBasePlayerSpace;

            axisX = Vector3.Cross(normal, Vector3.up).normalized;
            axisY = Vector3.Cross(axisX, normal).normalized;

            int index = activePointCount == maxSwirlPointCount ? swirlPointIndex : 0;

            for (int i = 0; i < numPoints; i++)
            {
                var point = swirlPoints[(index + i) % maxSwirlPointCount] - currentSwirlMidpoint;
                projected[i] = new Vector2(Vector3.Dot(point, axisX), Vector3.Dot(point, axisY));
            }

            return projected;
        }

        #endregion
    }

}