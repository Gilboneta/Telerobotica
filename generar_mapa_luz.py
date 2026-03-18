#!/usr/bin/env python3
import rclpy
from rosbag2_py import SequentialReader, StorageOptions, ConverterOptions
from geometry_msgs.msg import Twist
from rclpy.serialization import deserialize_message
from rosidl_runtime_py.utilities import get_message
import numpy as np
import matplotlib.pyplot as plt
import argparse

def main():
    #1. CONFIGURACIÓN DE ARGUMENTOS
    parser = argparse.ArgumentParser()
    parser.add_argument('bag_file') # Recibe la ruta de la carpeta del bag
    args = parser.parse_args()

    #2. APERTURA DEL ARCHIVO ROSBAG
    reader = SequentialReader()
    # Abrimos el archivo usando el motor sqlite3 (estándar en ROS 2 Humble/Foxy)
    reader.open(StorageOptions(uri=args.bag_file, storage_id='sqlite3'), 
                ConverterOptions('cdr', 'cdr'))
    
    # Obtenemos un diccionario de {nombre_del_tópico: tipo_de_mensaje}
    topic_types = {t.name: t.type for t in reader.get_all_topics_and_types()}
    
    cmd_data = []    # Guardará: (tiempo, vel_lineal, vel_angular)
    light_data = []  # Guardará: (tiempo, valor_luz)
    
    #3. LECTURA Y DESERIALIZACIÓN
    while reader.has_next():
        topic, data, t = reader.read_next()
        if topic == '/cmd_vel':
            # Convertimos los bytes binarios del bag a un objeto Twist de Python
            msg = deserialize_message(data, get_message(topic_types[topic]))
            cmd_data.append((t, msg.linear.x, msg.angular.z))
        elif topic == '/light_sensor':
            msg = deserialize_message(data, get_message(topic_types[topic]))
            # Si el mensaje tiene un campo .data (como Float32 o Int32), lo guardamos
            value = msg.data if hasattr(msg, 'data') else 0
            light_data.append((t, value))

    # Ordenamos por tiempo para asegurar que la integración sea cronológica
    cmd_data.sort()
    light_data.sort()
    
    # Filtramos mensajes donde el robot realmente se movió (v > 0.001)
    cmd_movimiento = [(t, vx, wz) for t, vx, wz in cmd_data if abs(vx) > 0.001 or abs(wz) > 0.001]
    
    if len(cmd_movimiento) < 2:
        print("No hay suficientes datos de movimiento.")
        return
    
    # 4. INTEGRACIÓN DE ODOMETRÍA (Dead Reckoning)
    # Como no tenemos GPS, estimamos la posición sumando los movimientos en el tiempo
    x, y, theta = 0.0, 0.0, 0.0
    positions = []
    light_values = []
    trajectory = [(0,0)] # Para dibujar la línea del camino
    
    for i in range(1, len(cmd_movimiento)):
        t_prev, vx_prev, wz_prev = cmd_movimiento[i-1]
        t_curr, vx_curr, wz_curr = cmd_movimiento[i]
        
        # El tiempo en ROS 2 viene en nanosegundos, convertimos a segundos (dt)
        dt = (t_curr - t_prev) * 1e-9
        
        if abs(wz_prev) < 0.001:
            # CASO LINEAL: Movimiento en línea recta
            x += vx_prev * dt * np.cos(theta)
            y += vx_prev * dt * np.sin(theta)
        else:
            # CASO CIRCULAR: El robot está girando mientras avanza (Cinemática diferencial)
            r = vx_prev / wz_prev # Radio de giro
            theta_new = theta + wz_prev * dt
            # Fórmulas de integración para un arco de círculo
            x += r * (np.sin(theta_new) - np.sin(theta))
            y += -r * (np.cos(theta_new) - np.cos(theta))
            theta = theta_new
        
        trajectory.append((x, y))
        
        # 5. SINCRONIZACIÓN LUZ-POSICIÓN
        # Si hubo una lectura de luz en este intervalo de tiempo, le asignamos esta (x, y)
        for lt, lv in light_data:
            if lt >= t_prev and lt <= t_curr:
                positions.append([x, y])
                light_values.append(lv)
    
    positions = np.array(positions)
    light_values = np.array(light_values)
    trajectory = np.array(trajectory)

    # 6. VISUALIZACIÓN FINAL 
    plt.figure(figsize=(12, 8))
    
    # Creamos el scatter plot (los puntos de luz)
    # El color (c) depende del valor de luz; el 'cmap' define la paleta de colores
    scatter = plt.scatter(positions[:,0], positions[:,1], 
                         c=light_values, cmap='plasma', s=40,
                         edgecolors='black', linewidth=0.3, alpha=0.8)
    
    # Dibujamos la línea de la trayectoria para ver por dónde pasó el robot
    plt.plot(trajectory[:,0], trajectory[:,1], 'k-', alpha=0.2, label='Trayectoria')
    
    plt.colorbar(scatter, label='Intensidad de Luz') # Barra lateral de colores
    plt.xlabel('X (metros)')
    plt.ylabel('Y (metros)')
    plt.title('Mapa de Intensidad de Luz Reconstruido')
    plt.axis('equal') # Importante: que 1m en X sea igual a 1m en Y
    plt.grid(True, alpha=0.3)
    plt.legend()
    plt.show()

if __name__ == '__main__':
    main()
