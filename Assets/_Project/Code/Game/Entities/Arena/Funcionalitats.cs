namespace IdleFrogs.Game
{
    // Interruptors de les parts del joc que es poden apagar per publicar sense
    // elles. L'arena i la recerca van juntes: els punts de recerca només surten
    // de l'arena. Es canvia a Resources/Arena (Activa).
    public static class Funcionalitats
    {
        // La cuina: els pantans fan diners o ingredients, el tren ven les
        // mosques a l'estació i el restaurant és de comandes (Resources/Cuina → Activa).
        public static bool Comandes
        {
            get
            {
                CuinaConfigSO c = CuinaConfigSO.Actual;
                return c != null && c.activa;
            }
        }

        public static bool ArenaIRecerca
        {
            get
            {
                ArenaConfigSO c = ArenaConfigSO.Actual;
                return c != null && c.activa;
            }
        }
    }
}
