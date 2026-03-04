using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Robotics.ROSTCPConnector; //Importa el ROS-TCP-Connector, que permite comunicar Unity con ROS usando TCP/IP
using RosMessageTypes.Geometry; // Necesario para TwistMsg

public class RosJoystickCmdVelPublisher : MonoBehaviour
{

    ROSConnection ros; //variable que almacenará la conexión con ROS
    public string topicName = "cmd_vel";
    
    public FixedJoystick joystick; //referencia al joistick del canvas

    public float linearSpeed = 0.1f;   // m/s
    public float angularSpeed = 0.1f;  // rad/s

    public float publishMessageFrequency = 0.05f; // Cada cuanto se envía el mensaje.
    private float timeElapsed; // contador de tiempo desde la última publicación
    
    
    // Start is called before the first frame update
    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance(); //crea o devuelve la conexión con ROS
        ros.RegisterPublisher<TwistMsg>(topicName); //registra un publisher en ROS del tipo TwistMsg en el topic cmd_vel 
    }

    // Update is called once per frame
    void Update()
    {
        timeElapsed += Time.deltaTime; //Time.deltaTime = tiempo que pasó desde el último frame (en segundos).

        if (timeElapsed > publishMessageFrequency) //Si el tiempo acumulado es mayor que un valor que queramos, se ejecuta accion
        {
            
            // Tomamos input del joystick
            Vector2 input = joystick.Direction; // X = horizontal, Y = vertical --> X, Y pertenecen a [-1,1]

            // Creamos mensaje Twist
            TwistMsg twist = new TwistMsg();
            twist.linear.x = input.y * linearSpeed;   // Se multiplica el input por la velocidad deseada de avance/retroceso
            twist.linear.y = 0f;
            twist.linear.z = 0f;

            twist.angular.x = 0f;
            twist.angular.y = 0f;
            twist.angular.z = -input.x * angularSpeed; // Se multiplica el input por la velocidad deseada de giro

            // Publicamos mensaje en ROS
            ros.Publish(topicName, twist);

            // Reseteamos el contador
            timeElapsed = 0f;
        }
    }
        
}
