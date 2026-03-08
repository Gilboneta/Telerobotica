import rclpy
from rclpy.node import Node
from rclpy.qos import qos_profile_sensor_data
from sensor_msgs.msg import CompressedImage
from std_msgs.msg import String, Float32MultiArray
from cv_bridge import CvBridge
from ultralytics import YOLO
import cv2  # Importante para guardar la imagen de diagnóstico

class NodoYolo(Node):
    def __init__(self):
        super().__init__('nodo_yolo')
        
        # 1. Cargamos el modelo
        self.get_logger().info("Cargando modelo YOLO...")
        self.modelo = YOLO('best.pt') 
        self.bridge = CvBridge()
        self.imagen_actual = None
        self._check_res = False # Bandera para imprimir la resolución solo una vez

        # 2. Suscripción al video comprimido
        # Asegúrate de que este tópico sea el correcto (/image_raw/compressed)
        self.create_subscription(
            CompressedImage, 
            '/image_raw/compressed', 
            self.guardar_video, 
            qos_profile_sensor_data)
        
        # 3. Suscripción a la orden de Unity
        self.create_subscription(String, '/yolo/orden', self.procesar_imagen, 10)

        # 4. Publicador de coordenadas
        self.publicador = self.create_publisher(Float32MultiArray, '/yolo/coordenadas', 10)
        
        self.get_logger().info("Python: ¡Listo y esperando órdenes de Unity!")

    def guardar_video(self, msg):
        # Convertir mensaje ROS a imagen OpenCV
        self.imagen_actual = self.bridge.compressed_imgmsg_to_cv2(msg, desired_encoding='bgr8')
        
        # LOG DE RESOLUCIÓN: Esto nos dirá la verdad sobre el tamaño
        if not self._check_res:
            alto, ancho, _ = self.imagen_actual.shape
            self.get_logger().info(f"RESOLUCIÓN DETECTADA: El robot envía {ancho}x{alto} píxeles")
            self._check_res = True

    def procesar_imagen(self, msg):
        if self.imagen_actual is None:
            self.get_logger().warning("Python: Aún no recibo imágenes del video.")
            return
            
        self.get_logger().info("Python: ¡Orden recibida! Procesando...")

        # --- DIAGNÓSTICO: Guardar lo que ve la IA ---
        cv2.imwrite('lo_que_ve_la_ia.jpg', self.imagen_actual)
        self.get_logger().info("FOTO GUARDADA: Revisa el archivo 'lo_que_ve_la_ia.jpg' para ver si coincide con Unity.")
        
        # Ejecutar detección
        resultados = self.modelo(self.imagen_actual) 

        if len(resultados[0].boxes) > 0:
            caja = resultados[0].boxes[0] 
            # xywhn devuelve valores normalizados (0 a 1)
            x, y, ancho, alto = caja.xywhn[0].tolist() 
            
            # Enviar a Unity
            mensaje = Float32MultiArray()
            mensaje.data = [x, y, ancho, alto]
            self.publicador.publish(mensaje)
            
            self.get_logger().info(f"Python: ¡Detectado! X:{x:.3f}, Y:{y:.3f} | Enviando a Unity...")
        else:
            self.get_logger().info("Python: No se detectó nada en esta imagen.")

def main(args=None):
    rclpy.init(args=args)
    nodo = NodoYolo()
    try:
        rclpy.spin(nodo)
    except KeyboardInterrupt:
        pass
    finally:
        nodo.destroy_node()
        rclpy.shutdown()

if __name__ == '__main__':
    main()
