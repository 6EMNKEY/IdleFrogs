namespace IdleFrogs.Game
{
    // Cada país té diversos territoris i cada territori és una zona del
    // guardat (la seva cadena de pantans, tren i restaurant). L'índex de la
    // zona és país × Maxim + territori: així afegir territoris a un país no
    // mou les zones dels altres.
    public static class Territoris
    {
        public const int Maxim = 10;

        public static int Zona(int pais, int territori) => pais * Maxim + territori;
        public static int PaisDe(int zona) => zona < 0 ? -1 : zona / Maxim;
        public static int TerritoriDe(int zona) => zona < 0 ? -1 : zona % Maxim;

        // El territori següent s'obre quan l'anterior arriba a la meitat dels pantans.
        public static bool HaArribatALaMeitat(int comprats, int pantans) => pantans > 0 && comprats * 2 >= pantans;
    }
}
