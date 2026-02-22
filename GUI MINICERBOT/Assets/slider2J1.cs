using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector; //Importa el ROS-TCP-Connector, que permite comunicar Unity con ROS
using RosMessageTypes.Sensor; //Para el tipo de mensaje que nos ofrece el tópico de la joint 2J1


public class slider2J1 : MonoBehaviour
{

     public Slider mySlider;
     private ROSConnection ros; //variable que almacenará la conexión con ROS
     public string topicName = "/joint_states_simulation"; //Tópico para joint del simulador
    
    // Start is called before the first frame update
    void Start()
    {
    	ros = ROSConnection.GetOrCreateInstance(); 
    	ros.RegisterPublisher<JointStateMsg>(topicName);
    	
    	// Listener: cada vez que el slider cambie, publica
        mySlider.onValueChanged.AddListener(delegate { ActualizarJoint();} );
        ActualizarJoint();
    }

    void ActualizarJoint() {
    
        // Crear un mensaje JointState
        JointStateMsg jointStateMsg = new JointStateMsg();

        // Nombre de la articulación (puedes poner el nombre que uses en tu robot)
        jointStateMsg.name = new string[] { "2J1" };

        // Posición actual del slider como valor de la articulación
        jointStateMsg.position = new double[] { mySlider.value, 0.0 };
        
        jointStateMsg.velocity = new double[] { 200.0 };

        // Publicar en ROS
        ros.Publish(topicName, jointStateMsg);
    
    }
}
