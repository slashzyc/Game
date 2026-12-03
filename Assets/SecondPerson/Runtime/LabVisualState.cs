using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    public sealed class LabVisualState : MonoBehaviour
    {
        public GameObject sensorOnRack;
        public GameObject sensorInSocket;
        public GameObject carriedSensor;
        public Light statusLight;
        public Renderer statusLens;
        public Material idleMaterial;
        public Material poweredMaterial;
        public GameObject correctedPage;
        public GameObject originalPage;
        public Transform doorLeaf;
        public Vector3 closedPosition;
        public Vector3 openPosition;
        public bool doorOpen;
        public TextMesh deviceDisplay;
        public TextMesh calibrationDisplay;
        public TextMesh recordDisplay;

        public void Apply(GameState state)
        {
            if (sensorOnRack) sensorOnRack.SetActive(state.SensorLocation == SensorPosition.Rack);
            if (sensorInSocket) sensorInSocket.SetActive(state.SensorLocation == SensorPosition.Installed);
            if (carriedSensor) carriedSensor.SetActive(false);
            if (statusLight) statusLight.enabled = state.PowerOn;
            if (statusLens) statusLens.sharedMaterial = state.PowerOn ? poweredMaterial : idleMaterial;
            if (originalPage) originalPage.SetActive(!state.MinusSignCorrected);
            if (correctedPage) correctedPage.SetActive(state.MinusSignCorrected);
            if (deviceDisplay) deviceDisplay.text = !state.PowerOn ? "STANDBY\n等待供电" : state.SensorLocation != SensorPosition.Installed ? "S-17\n等待传感器" : "READY\n准备测量";
            if (calibrationDisplay) calibrationDisplay.text = state.Calibrated ? "REFERENCE 0.00\nRESIDUAL 0.00" : "REFERENCE 0.00\nREADING +0.02";
            if (recordDisplay) recordDisplay.text = "签字前的记录\n" + state.Evidence.Count + " 份证据已归档\n" + state.Experiments.Count + " 次追加测试";
        }

        void Update()
        {
            if (doorLeaf) doorLeaf.localPosition = Vector3.MoveTowards(doorLeaf.localPosition, doorOpen ? openPosition : closedPosition, Time.deltaTime * 1.2f);
        }
    }
}
