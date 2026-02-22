using UnityEngine;

public class resetButton: MonoBehaviour
{
    public RosJoystickCmdVelPublisher movementScript; //Variable que almacena una referencia al script que gestiona el movimiento

    // Función que se llamará al pulsar el boton de STOP
    public void Reset()
    {
        if (movementScript != null)
        {
            movementScript.enabled = true;
        }

    }
}
