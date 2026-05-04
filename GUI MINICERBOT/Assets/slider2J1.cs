using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;


public class slider2J1 : MonoBehaviour
{
   [Header("UI")]
   public Slider toolSlider;


   [Header("ROS")]
   public string jointName = "2J1";
   public string topicName = "/joint_states";


   private ROSConnection ros;
   double currentValue;


   void Start()
   {
       // Obtener instancia de ROS
       ros = ROSConnection.GetOrCreateInstance();


       // Registrar publisher UNA sola vez
       ros.RegisterPublisher<JointStateMsg>(topicName);


       // Configurar slider
       toolSlider.minValue = 0;
       toolSlider.maxValue = 400000f;
       toolSlider.value = 0;


       // Añadir listener para enviar datos cuando se mueve
       toolSlider.onValueChanged.AddListener(OnSliderChanged);


       currentValue = toolSlider.value;
   }


   void OnDestroy(){
       toolSlider.onValueChanged.RemoveListener(OnSliderChanged);
   }


   public void OnSliderChanged(float value)
   {
       currentValue = value;
       Debug.Log("Valor del slider recibido: " + currentValue);


   }


   void Update(){
       JointStateMsg msg = new JointStateMsg();
       msg.name = new string[] { jointName };
       msg.position = new double[] { currentValue };
       msg.velocity = new double[] { 0 };
       msg.effort = new double[] { 0 };


       ros.Publish(topicName, msg);
   }
}

