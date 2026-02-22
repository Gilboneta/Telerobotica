using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Geometry;

public class emergencyStop : MonoBehaviour
{
    public RosJoystickCmdVelPublisher movementScript; //Variable que almacena una referencia al script que gestiona el movimiento
    ROSConnection ros;
    public string topicName = "/cmd_vel";

    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<TwistMsg>(topicName);
    }

    // Función que se llamará al pulsar el boton de STOP
    public void Stop()
    {
        if (movementScript != null)
        {
            movementScript.enabled = false;
        }

        TwistMsg stopMsg = new TwistMsg();
        stopMsg.linear.x = 0;
        stopMsg.linear.y = 0;
        stopMsg.linear.z = 0;
        stopMsg.angular.x = 0;
        stopMsg.angular.y = 0;
        stopMsg.angular.z = 0;

        ros.Publish(topicName, stopMsg);

    }
}
