using UnityEngine;

namespace SundayServiceKart
{
    public sealed partial class KartArtInstance
    {
        // Work in hand space so shorter and taller drivers grip the same
        // equipment. A guard tracks the other elbow, never the blade.
        internal void MartialPose(Transform prop, int kind, float t, bool guard)
        {
            var d=driver;
            float wind=Mathf.SmoothStep(0,1,t/.14f), cut=Mathf.SmoothStep(0,1,(t-.14f)/.39f);
            float settle=Mathf.SmoothStep(0,1,(t-.53f)/.47f);
            float start=wind-cut, follow=cut-settle, snap=Mathf.Sin(cut*Mathf.PI);
            bool staff=kind==SimRace.Bo, katana=kind==SimRace.Katana;
            float extension=17*start-64*follow;
            d.right.arm.localRotation=Quaternion.Euler(19-36*start,32+extension,-9*snap);
            d.right.elbow.localRotation=Quaternion.Euler(-25+18*snap,-19-21*follow,0);
            d.head.localRotation*=Quaternion.Euler(8*snap,-13*follow+9*start,0);

            float yaw=staff?-9+58*start-59*follow:-42+61*start-103*follow;
            float roll=staff?7+16*start-18*follow:katana?45+14*start-68*follow:51+22*start-41*follow;
            var palm=d.right.elbow.TransformPoint(-.078f,.045f,.317f);
            var grip=d.transform.rotation*Quaternion.Euler(0,yaw,roll-(staff?5:38)*snap);
            if(staff)
            {
                d.left.arm.localRotation=Quaternion.Euler(22+9*snap,-36+extension*.88f,0);
                d.left.elbow.localRotation=Quaternion.Euler(-39,12,0);
                var leftPalm=d.left.elbow.TransformPoint(.078f,.045f,.317f);
                var axis=(palm-leftPalm).normalized;
                if(axis.sqrMagnitude>.1f)
                    grip=Quaternion.FromToRotation(grip*Vector3.right,axis)*grip;
                prop.SetPositionAndRotation((palm+leftPalm)*.5f,grip);
                return;
            }

            prop.SetPositionAndRotation(palm+grip*Vector3.right*(.64f*prop.localScale.x),grip);
            if(kind==SimRace.Sword)
            {
                d.left.arm.localRotation=Quaternion.Euler(guard?18:48,guard?17:-32,0);
                d.left.elbow.localRotation=Quaternion.Euler(-48,guard?-17:-4,0);
                var shield=prop.GetChild(0);
                var at=d.left.elbow.TransformPoint(.078f,.18f,.46f);
                shield.SetPositionAndRotation(at,d.transform.rotation*Quaternion.Euler(-13,guard?-5:-53,12*snap));
            }
            else
            {
                d.left.arm.localRotation*=Quaternion.Euler(14*(follow-start),-45*start,0);
                if(kind==SimRace.Nunchucks)
                    prop.GetChild(0).localRotation=Quaternion.Euler(0,19*snap,-122+360*wind+360*cut+122*snap);
            }
        }
    }
}
