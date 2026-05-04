using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;


public class slider2J2 : MonoBehaviour
{
   [Header("UI")]
   public Slider toolSlider;


   [Header("ROS")]
   public string jointName = "2J2";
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
       toolSlider.minValue = -20000;
       toolSlider.maxValue = 20000f;
       toolSlider.value = 20000;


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
