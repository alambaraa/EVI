using UnityEngine;
namespace OxygenZero
{
    public static class Workshop
    {
        public const int Count=9;
        public static readonly string[] Items={"Traje reforzado","Emisor láser","Reserva de aire","Motor","Turbo","Blindaje","Torreta","Depósito de O2","Batería"};
        public static readonly string[] Help={
            "+40 puntos de vida", "+50 % de daño por disparo", "Un minuto extra de aire",
            "+25 % de velocidad", "Impulso con Espacio", "Absorbe el 60 % del daño",
            "Disparo automático a bordo", "Mitad de consumo al conducir", "70 s extra de conducción"};
        public static readonly Vector3Int[] Price={new(4,2,1),new(3,3,3),new(2,4,1),
            new(4,1,1),new(3,2,1),new(6,1,2),new(5,2,4),new(2,4,2),new(2,2,3)};
        public static readonly string[] Materials={"Chatarra","Cristal","Circuito"};
        public static readonly string[] Perks={"Disparo doble","Fuego rápido","Perforación","Dron de apoyo","Regeneración","Paso ligero"};
        public static readonly string[] Effects={"Añade otro proyectil en cada salva.","Dispara un 35 % más rápido.","Atraviesa un enemigo adicional.","Aumenta el fuego de apoyo.","Recupera 2 de vida por segundo.","Corre un 20 % más rápido."};
    }
}
