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
    parser = argparse.ArgumentParser()
    parser.add_argument('bag_file')
    args = parser.parse_args()

    # Leer bag
    reader = SequentialReader()
    reader.open(StorageOptions(uri=args.bag_file, storage_id='sqlite3'), 
                ConverterOptions('cdr', 'cdr'))
    
    topic_types = {t.name: t.type for t in reader.get_all_topics_and_types()}
    
    # Almacenar datos
    cmd_data = []  # (timestamp, linear_x, angular_z)
    light_data = []  # (timestamp, value)
    
    # Leer mensajes
    while reader.has_next():
        topic, data, t = reader.read_next()
        if topic == '/cmd_vel':
            msg = deserialize_message(data, get_message(topic_types[topic]))
            cmd_data.append((t, msg.linear.x, msg.angular.z))
        elif topic == '/light_sensor':
            msg = deserialize_message(data, get_message(topic_types[topic]))
            value = msg.data if hasattr(msg, 'data') else 0
            light_data.append((t, value))

    cmd_data.sort()
    light_data.sort()
    
    print(f"Total cmd_vel: {len(cmd_data)}")
    print(f"Total light_sensor: {len(light_data)}")

    # Filtrar solo mensajes con movimiento
    cmd_movimiento = [(t, vx, wz) for t, vx, wz in cmd_data if abs(vx) > 0.001 or abs(wz) > 0.001]
    
    print(f"Cmd_vel con movimiento: {len(cmd_movimiento)} de {len(cmd_data)}")
    
    if len(cmd_movimiento) < 2:
        print("No hay suficientes mensajes con movimiento")
        return
    
    # Integrar posición
    x, y, theta = 0.0, 0.0, 0.0
    positions = []
    light_values = []
    trajectory = [(0,0)]
    
    for i in range(1, len(cmd_movimiento)):
        t_prev, vx_prev, wz_prev = cmd_movimiento[i-1]
        t_curr, vx_curr, wz_curr = cmd_movimiento[i]
        
        dt = (t_curr - t_prev) * 1e-9
        
        if abs(vx_prev) > 0.001 or abs(wz_prev) > 0.001:
            if abs(wz_prev) < 0.001:
                x += vx_prev * dt * np.cos(theta)
                y += vx_prev * dt * np.sin(theta)
            else:
                r = vx_prev / wz_prev
                theta_new = theta + wz_prev * dt
                x += r * (np.sin(theta_new) - np.sin(theta))
                y += -r * (np.cos(theta_new) - np.cos(theta))
                theta = theta_new
            
            trajectory.append((x, y))
            
            for lt, lv in light_data:
                if lt >= t_prev and lt <= t_curr:
                    positions.append([x, y])
                    light_values.append(lv)
    
    positions = np.array(positions)
    light_values = np.array(light_values)
    trajectory = np.array(trajectory)

    if len(positions) == 0:
        print("No se asignaron valores de luz")
        return

    print(f"\nPuntos con luz: {len(positions)}")
    print(f"Rango X: [{positions[:,0].min():.3f}, {positions[:,0].max():.3f}] metros")
    print(f"Rango Y: [{positions[:,1].min():.3f}, {positions[:,1].max():.3f}] metros")
    print(f"Rango luz: [{light_values.min():.3f}, {light_values.max():.3f}]")


    plt.figure(figsize=(12, 8))

    cmap = 'plasma'       # Morado -> amarillo (otra versión)
 
    
    scatter = plt.scatter(positions[:,0], positions[:,1], 
                         c=light_values, cmap=cmap, s=40,
                         edgecolors='black', linewidth=0.3, alpha=0.8)
    
    plt.plot(trajectory[:,0], trajectory[:,1], 'k-', alpha=0.2, linewidth=1, label='Trayectoria')
    
    cbar = plt.colorbar(scatter, label='Valor luz', shrink=0.8)
    cbar.ax.tick_params(labelsize=10)
    
    plt.xlabel('X (m)', fontsize=12)
    plt.ylabel('Y (m)', fontsize=12)
    plt.title(f'Mapa de luz - {len(positions)} mediciones', fontsize=14, fontweight='bold')
    plt.axis('equal')
    plt.grid(True, alpha=0.2, linestyle='--')
    plt.legend()
    
    plt.tight_layout()
    plt.show()

if __name__ == '__main__':
    main()
