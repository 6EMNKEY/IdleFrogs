namespace IdleFrogs.UI
{
    // L'ordre de dibuix de cada canvas i la carpeta on va a la jerarquia
    // (Disseny/GUIA_UI.md). Per bandes, de sota a sobre:
    //   HUD 0–9 · panells de l'escena 10–29 · guies 30–39 · panells globals 40–59 ·
    //   finestres a sobre 60–79 · avisos importants 100–119 · efectes 120–139.
    // IdleFrogs → UI → 6. Ordenar la jerarquia ho aplica; els generadors també.
    public static class OrdresDeCanvas
    {
        public const int HUD = 0;
        public const int Cuina = 10, Ventall = 11, PopUps = 20;
        public const int GuiaCuina = 35;
        public const int Botiga = 40, Ajustos = 42, Inventari = 43, Calendari = 44, Cadena = 46, Compte = 47, Comentaris = 48;
        public const int Confirmacio = 60, ConfirmacioEscrita = 65;
        public const int Carrega = 58;
        public const int Privacitat = 110, AltreDispositiu = 115;
        public const int Efectes = 120, AvisBreu = 130;
        // Per sobre de tot (es creen en joc).
        public const int FletxaDeLaGuia = 300, BombollaDInformacio = 500;

        public const string CarpetaHUD = "HUD", CarpetaPanells = "Panells", CarpetaGuies = "Guies",
                            CarpetaPopups = "Popups", CarpetaAvisos = "Avisos", CarpetaEfectes = "Efectes";
        public static readonly string[] Carpetes = { CarpetaHUD, CarpetaPanells, CarpetaGuies, CarpetaPopups, CarpetaAvisos, CarpetaEfectes };

        // L'ordre i la carpeta d'un canvas pel seu nom (false: un que no és de la llista).
        public static bool Lloc(string nom, out int ordre, out string carpeta)
        {
            carpeta = CarpetaPanells;
            switch (nom)
            {
                case "CanvasHUD": ordre = HUD; carpeta = CarpetaHUD; return true;
                case "CanvasPrestigi": case "CanvasArena": case "CanvasRecerca": ordre = HUD; return true;
                case "CanvasCuina": ordre = Cuina; return true;
                case "CanvasVentall": ordre = Ventall; return true;
                case "CanvasPopUps": ordre = PopUps; return true;
                case "CanvasGuiaCuina": ordre = GuiaCuina; carpeta = CarpetaGuies; return true;
                case "CanvasBotiga": ordre = Botiga; return true;
                case "CanvasAjustos": ordre = Ajustos; return true;
                case "CanvasInventari": ordre = Inventari; return true;
                case "CanvasCalendari": ordre = Calendari; return true;
                case "CanvasCadena": ordre = Cadena; return true;
                case "CanvasCompte": ordre = Compte; return true;
                case "CanvasComentaris": ordre = Comentaris; return true;
                case "CanvasPrivacitat": ordre = Privacitat; carpeta = CarpetaAvisos; return true;
                case "CanvasCarrega": ordre = Carrega; return true;
                case "CanvasEffects": ordre = Efectes; carpeta = CarpetaEfectes; return true;
            }
            if (nom != null && nom.StartsWith("CanvasConfirmaci")) { ordre = Confirmacio; carpeta = CarpetaPopups; return true; }
            ordre = 0;
            return false;
        }
    }
}
