using System.Collections; //Siempre necesario
using System.Collections.Generic; //Siempre necesario
using UnityEngine; //Siempre necesario

public class CameraFollow : MonoBehaviour
{

    public Transform target; //creamos un objeto de tipo Transform, public hace que aparezca en el inspector de Unity
    public Vector3 offset = new Vector3(0, 2, -4); //offset es un vector que define la posición relativa de la cámara respecto a la pelota
    public Vector3 camRotation = new Vector3(20, 0, 0); //Es el ángulo de inclinación de la cámara
    // Start is called before the first frame update


    // Update is called once per frame
    void LateUpdate() //se llama una vez por frame, después de que todos los Update() se hayan ejecutado
    {
    	if (target != null) { //Evita errores si hemos olvidado arrastrar la pelota al campo Target en el Inspector
    	    transform.position = target.position + offset; //mueve la cámara a la posición de la pelota + el offset
    	    transform.rotation = Quaternion.Euler(camRotation); //fija la orientación del objeto
    	}
    }
}
