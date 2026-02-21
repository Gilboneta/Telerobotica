using UnityEngine;
using UnityEngine.UI; //Para manejar componentes de UI, en este caso RawImage --> la cámara
using Unity.Robotics.ROSTCPConnector; //Importa el ROS-TCP-Connector, que permite comunicar Unity con ROS
using RosMessageTypes.Sensor; //Para el tipo de mensaje que nos ofrece el tópico de la cámara
using TMPro; //Necesario para detectar el Dropdown (menú opciones)

public class CameraSubscriber : MonoBehaviour
{

    public RawImage rawImage; //Variable que almacena una referenia del RawImage (component de UI para mostrar imágenes) del Canvas
    public TMP_Dropdown selector; //Variable que almacena una referenia del Dropdown (component de UI para mostrar menú) del Canvas
    
    public string topicSimulador = "/simulated_camera/image_raw/compressed"; //Tópico para simulador
    public string topicReal = "/image_raw/compressed"; //Tópico para la cámara del móvil
    
    private ROSConnection ros; //variable que almacenará la conexión con ROS
    
    private string topicActual;

    // Start is called before the first frame update
    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance(); //crea o devuelve la conexión con ROS
        
        // Configura el menú para que, al cambiar de opción en Play, se actualice la cámara automáticamente.
        selector.onValueChanged.AddListener(delegate { ActualizarConexion(); });
        
        ActualizarConexion();
    }
    
    void ActualizarConexion()
    {

	if (!string.IsNullOrEmpty(topicActual))
        {
            ros.Unsubscribe(topicActual);
        }

        topicActual = (selector.value == 0) ? topicSimulador : topicReal;

        ros.Subscribe<CompressedImageMsg>(topicActual, topic_callback);
        
    }

    void topic_callback(CompressedImageMsg message)
    {
        Texture2D tex = new Texture2D(2, 2);  //Unity no puede dibujar directamente los bytes de ROS; necesitamos convertirlos en una textura que Unity pueda manejar.
        tex.LoadImage(message.data);          //Toma los bytes de ROS y los convierte en una imagen que Unity puede mostrar.     
        rawImage.texture = tex;      	      //Asigna la textura que acabamos de crear/descomprimir al RawImage de la UI
    }         

}
