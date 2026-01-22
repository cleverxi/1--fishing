using UnityEngine;

namespace CyberFishing.Player
{
    public sealed class HumanoidRig : MonoBehaviour
    {
        public Transform body;
        public Transform head;
        public Transform armL;
        public Transform armR;
        public Transform legL;
        public Transform legR;

        public void Refresh()
        {
            body = transform.Find("Body");
            head = transform.Find("Head");
            armL = transform.Find("Arm_L");
            armR = transform.Find("Arm_R");
            legL = transform.Find("Leg_L");
            legR = transform.Find("Leg_R");
        }

        private void Awake()
        {
            Refresh();
        }
    }
}

