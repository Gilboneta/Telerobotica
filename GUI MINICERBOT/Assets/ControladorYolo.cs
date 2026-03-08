using UnityEngine;
using UnityEngine.UI;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Std; // Aquí están StringMsg y Float32MultiArrayMsg

public class ControladorYolo : MonoBehaviour
{
    public RawImage pantallaVideo; 
    public Button botonBuscar;     
    public GameObject prefabRecuadro; 

    private ROSConnection ros;
    private GameObject recuadroActual;

    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        
        // AHORA USAMOS StringMsg EN LUGAR DE EmptyMsg
        ros.RegisterPublisher<StringMsg>("/yolo/orden");
        ros.Subscribe<Float32MultiArrayMsg>("/yolo/coordenadas", RecibirRespuesta);

        botonBuscar.onClick.AddListener(PedirDeteccion);
    }

    void PedirDeteccion()
    {
        Debug.Log("Botón pulsado. Pidiendo a Python que busque...");
        // Enviamos un mensaje de texto real para que el socket no colapse
        ros.Publish("/yolo/orden", new StringMsg("buscar"));
    }

    void RecibirRespuesta(Float32MultiArrayMsg mensaje)
    {
        Debug.Log($"¡Coordenadas recibidas en Unity! X:{mensaje.data[0]}, Y:{mensaje.data[1]}");
        float x = mensaje.data[0];
        float y = mensaje.data[1];
        float ancho = mensaje.data[2];
        float alto = mensaje.data[3];

        DibujarRecuadro(x, y, ancho, alto);
    }

    void DibujarRecuadro(float x, float y, float w, float h)
    {
    if (recuadroActual != null) Destroy(recuadroActual); 

    recuadroActual = Instantiate(prefabRecuadro, pantallaVideo.transform);
    RectTransform rt = recuadroActual.GetComponent<RectTransform>();

    // 1. Anclajes al centro (El RawImage debe estar en 320x240)
    rt.anchorMin = new Vector2(0.5f, 0.5f);
    rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.pivot = new Vector2(0.5f, 0.5f);

    // 2. Usamos el tamaño exacto que configuraste
    float anchoUI = pantallaVideo.rectTransform.rect.width; // 320
    float altoUI = pantallaVideo.rectTransform.rect.height; // 240

    // 3. MATEMÁTICAS DIRECTAS (Sin rotaciones)
    // YOLO X:0(izq) a 1(der) -> Unity X:-160 a +160
    float posX = (x - 0.5f) * anchoUI;
    
    // YOLO Y:0(arriba) a 1(abajo) -> Unity Y:+120 a -120
    float posY = (0.5f - y) * altoUI; 

    rt.anchoredPosition = new Vector2(posX, posY);

    // 4. Tamaño proporcional
    rt.sizeDelta = new Vector2(w * anchoUI, h * altoUI);
    
    // 5. Reset de escala y traer al frente
    rt.localScale = Vector3.one;
    rt.SetAsLastSibling();

    Debug.Log($"[OK] IA({x:F2}, {y:F2}) -> Unity Pos Local: {rt.anchoredPosition}");
    }
}
