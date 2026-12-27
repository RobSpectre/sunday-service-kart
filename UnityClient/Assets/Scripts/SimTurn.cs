using System;

namespace SundayServiceKart
{
    // An attitude as a unit quaternion, in the order Unity uses. Turning a
    // kart over in the race needs one that behaves the same on every machine.
    public struct SimTurn
    {
        public float X, Y, Z, W;

        public static readonly SimTurn None = new SimTurn { W = 1 };

        // A rotation vector points along the axis. Its length is the angle.
        public static SimTurn Vector(float x, float y, float z)
        {
            float angle = (float)Math.Sqrt(x*x+y*y+z*z);
            if (angle < 1e-6f) return None;
            float s = (float)Math.Sin(angle*.5f)/angle;
            return new SimTurn { X = x*s, Y = y*s, Z = z*s, W = (float)Math.Cos(angle*.5f) };
        }

        // Roll about Z, then pitch about X, then yaw about Y.
        public static SimTurn Pose(float yaw, float pitch, float roll) =>
            Vector(0,yaw,0)*Vector(pitch,0,0)*Vector(0,0,roll);

        public static SimTurn operator *(SimTurn a, SimTurn b) => new SimTurn {
            X = a.W*b.X + a.X*b.W + a.Y*b.Z - a.Z*b.Y,
            Y = a.W*b.Y - a.X*b.Z + a.Y*b.W + a.Z*b.X,
            Z = a.W*b.Z + a.X*b.Y - a.Y*b.X + a.Z*b.W,
            W = a.W*b.W - a.X*b.X - a.Y*b.Y - a.Z*b.Z
        };

        public SimTurn Inverse => new SimTurn { X = -X, Y = -Y, Z = -Z, W = W };

        public SimTurn Unit()
        {
            float n = 1/(float)Math.Sqrt(X*X+Y*Y+Z*Z+W*W);
            return new SimTurn { X = X*n, Y = Y*n, Z = Z*n, W = W*n };
        }

        public void Turn(float x, float y, float z, out float rx, out float ry, out float rz)
        {
            float tx = 2*(Y*z-Z*y), ty = 2*(Z*x-X*z), tz = 2*(X*y-Y*x);
            rx = x + W*tx + Y*tz - Z*ty;
            ry = y + W*ty + Z*tx - X*tz;
            rz = z + W*tz + X*ty - Y*tx;
        }

        // How much of the roof still points at the sky.
        public float Upright => 1-2*(X*X+Z*Z);

        // The shortest way round as a rotation vector.
        public void Shortest(out float x, out float y, out float z)
        {
            float sign = W < 0 ? -1 : 1;
            float s = (float)Math.Sqrt(X*X+Y*Y+Z*Z);
            float scale = s < 1e-6f ? 2*sign : sign*2*(float)Math.Atan2(s,sign*W)/s;
            x = X*scale; y = Y*scale; z = Z*scale;
        }

        public void Angles(out float yaw, out float pitch, out float roll)
        {
            Turn(0,0,1,out float fx,out float fy,out float fz);
            Turn(1,0,0,out _,out float ry,out _);
            Turn(0,1,0,out _,out float uy,out _);
            yaw = (float)Math.Atan2(fx,fz);
            pitch = (float)Math.Asin(Math.Max(-1,Math.Min(1,-fy)));
            roll = (float)Math.Atan2(ry,uy);
        }
    }
}
