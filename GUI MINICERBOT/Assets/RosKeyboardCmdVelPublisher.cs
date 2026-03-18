using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector; //Importa el ROS-TCP-Connector, que permite comunicar Unity con ROS usando TCP/IP
using RosMessageTypes.Geometry; // Necesario para TwistMsg

public class RosKeyboardCmdVelPublisher : MonoBehaviour
{
    ROSConnection ros; //variable que almacenará la conexión con ROS
    public string topicName = "cmd_vel";

    public float linearOmmi = 0.05f;
    public float linearSpeed = 0.1f;   // m/s
    public float angularSpeed = 0.1f;  // rad/s

    public float publishMessageFrequency = 0.05f; // Cada cuanto se envía el mensaje.
    private float timeElapsed; // contador de tiempo desde la última publicación
    
    /* ESTO LO UTILIZABA PARA ILUMINAR UNAS IMAGENES EN CANVA SEGÚN QUE TECLA SE PRESIONARA
    //Estas variables son las que hacen referencia a cada imagen en el Canvas
    public Image imgW;
    public Image imgA;
    public Image imgS;
    public Image imgD;

    public Color colorNormal = Color.gray;
    public Color colorPulsado = Color.yellow;
    */

    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance(); //crea o devuelve la conexión con ROS
        ros.RegisterPublisher<TwistMsg>(topicName); //registra un publisher en ROS del tipo TwistMsg en el topic cmd_vel
    }

    void Update() //SI no se usa el timeElapsed, la cantidad de veces que se llama depende del framerate (FPS) de tu juego. 
    		  // Satura ROS → tu robot puede no procesar todos los mensajes.
		  //Inestable → si el juego va más lento o rápido, la frecuencia cambia.
		  //No controlas la velocidad real del robot, porque los mensajes llegan demasiado rápido o lento.
    {
    
         /*ACTUALIZAR COLOR DE LAS IMAGENES SEGÚN LA TECLA PULSADA
    	//En cada frame, actualizamos el color según que tecla esté pulsada
        imgW.color = Input.GetKey(KeyCode.W) ? colorPulsado : colorNormal;
        imgS.color = Input.GetKey(KeyCode.S) ? colorPulsado : colorNormal;
        imgA.color = Input.GetKey(KeyCode.A) ? colorPulsado : colorNormal;
        imgD.color = Input.GetKey(KeyCode.D) ? colorPulsado : colorNormal;
        */   
    
        timeElapsed += Time.deltaTime; //Time.deltaTime = tiempo que pasó desde el último frame (en segundos).

        if (timeElapsed > publishMessageFrequency) //Si el tiempo acumulado es mayor que un valor que queramos, se ejecuta accion
        {
            float moveZ = 0f; // variables que guardarán la velocidad lineal que queremos enviar al robot para avance retroceso
            float moveY = 0f; //  variables que guardarán la velocidad lineal que queremos enviar al robot para omnidireccional
            float moveX = 0f; // variables que guardarán la velocidad angular que queremos enviar al robot

            if (Input.GetKey(KeyCode.W)) moveZ = linearSpeed;
            if (Input.GetKey(KeyCode.S)) moveZ = -linearSpeed;
            if (Input.GetKey(KeyCode.A)) moveX = angularSpeed;
            if (Input.GetKey(KeyCode.D)) moveX = -angularSpeed;
            if (Input.GetKey(KeyCode.LeftArrow)) moveY = linearOmmi;
            if (Input.GetKey(KeyCode.RightArrow)) moveY = -linearOmmi;

            // Crear mensaje Twist
            TwistMsg twist = new TwistMsg();
            twist.linear.x = moveZ;
            twist.linear.y = moveY;
            twist.linear.z = 0f;

            twist.angular.x = 0f;
            twist.angular.y = 0f;
            twist.angular.z = moveX;

            // Publicar mensaje
            ros.Publish(topicName, twist);

            timeElapsed = 0;
        }
    }
}

