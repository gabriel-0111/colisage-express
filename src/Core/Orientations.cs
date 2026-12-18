namespace CalageMeubles.Core
{
    /// <summary>
    /// Les trois faces de pose d'un colis et leurs rotations pour SolidWorks.
    /// Repère du modèle : X = longueur, Y = hauteur, Z = largeur. Repère de la palette : X, Z au sol, Y vertical.
    /// </summary>
    public static class Orientations
    {
        public static readonly OrientationMeuble[] Toutes = { OrientationMeuble.Debout, OrientationMeuble.SurLeDos, OrientationMeuble.SurLeCote };

        public static string Nom(OrientationMeuble o)
        {
            switch (o)
            {
                case OrientationMeuble.SurLeDos: return Langue.T("couché sur le dos");
                case OrientationMeuble.SurLeCote: return Langue.T("sur le côté");
                default: return Langue.T("debout");
            }
        }

        /// <summary>Dimensions du colis posé dans ce sens : {selon X, selon Z, hauteur} (mm).</summary>
        public static double[] Dimensions(ModeleMeuble m, OrientationMeuble o)
        {
            switch (o)
            {
                case OrientationMeuble.SurLeDos: return new[] { m.Longueur, m.Hauteur, m.Largeur };
                case OrientationMeuble.SurLeCote: return new[] { m.Hauteur, m.Largeur, m.Longueur };
                default: return new[] { m.Longueur, m.Largeur, m.Hauteur };
            }
        }

        /// <summary>Copie du modèle posé dans ce sens (dimensions échangées). Couché, le centre de gravité est pris à mi-hauteur.</summary>
        public static ModeleMeuble Orienter(ModeleMeuble m, OrientationMeuble o)
        {
            if (o == OrientationMeuble.Debout)
                return m;
            ModeleMeuble copie = m.Copier();
            double[] d = Dimensions(m, o);
            copie.Longueur = d[0];
            copie.Largeur = d[1];
            copie.Hauteur = d[2];
            copie.HauteurCdg = null;
            return copie;
        }

        /// <summary>
        /// Rotation SolidWorks (9 réels, rangée par lignes, convention p' = p·R) : d'abord la face de pose,
        /// puis la rotation de 90° autour de la verticale si le colis est pivoté.
        /// Chaque ligne est l'image d'un axe du modèle dans le repère de la palette.
        /// </summary>
        public static double[] Rotation(OrientationMeuble o, bool pivote)
        {
            double[] face;
            switch (o)
            {
                // Largeur verticale : X → X, Y (hauteur) → −Z, Z (largeur) → Y.
                case OrientationMeuble.SurLeDos: face = new double[] { 1, 0, 0, 0, 0, -1, 0, 1, 0 }; break;
                // Longueur verticale : X (longueur) → Y, Y (hauteur) → −X, Z → Z.
                case OrientationMeuble.SurLeCote: face = new double[] { 0, 1, 0, -1, 0, 0, 0, 0, 1 }; break;
                default: face = new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 }; break;
            }
            if (!pivote)
                return face;
            // Pivot de 90° autour de Y : X → −Z, Z → X.
            double[] pivot = { 0, 0, -1, 0, 1, 0, 1, 0, 0 };
            double[] r = new double[9];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    for (int k = 0; k < 3; k++)
                        r[3 * i + j] += face[3 * i + k] * pivot[3 * k + j];
            return r;
        }
    }
}
