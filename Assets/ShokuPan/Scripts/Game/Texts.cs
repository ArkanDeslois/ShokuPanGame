using ShokuPan.Core;

namespace ShokuPan.Game
{
    /// <summary>Todos los textos del juego en un solo lugar, listos para localizar más adelante.</summary>
    public static class Texts
    {
        public static string Block(BlockReason reason)
        {
            switch (reason)
            {
                case BlockReason.HandsFull: return "Manos llenas";
                case BlockReason.NoIngredients: return "Sin masa: llama al proveedor";
                case BlockReason.NoCleanTray: return "Sin bandeja limpia: friega";
                case BlockReason.NoFilling: return "Falta el relleno: llama al proveedor";
                case BlockReason.StationBusy: return "Ocupado";
                case BlockReason.VitrinaFull: return "Vitrina llena";
                case BlockReason.MissingBread: return "Falta pan para el pedido";
                case BlockReason.NeedOrder: return "Arma el pedido en la vitrina";
                case BlockReason.CustomerGone: return "El cliente se fue: devuelve los panes";
                case BlockReason.NeedDough: return "Trae masa fermentada";
                case BlockReason.NothingToBuy: return "No falta nada";
                case BlockReason.NoCredit: return "Sin crédito";
                case BlockReason.RecipeLocked: return "Esta mesa llega más adelante";
                case BlockReason.NeedGriddleFilling: return "Primero el relleno de la plancha";
                case BlockReason.NoDoughIngredient: return "Falta matcha: llama al proveedor";
                case BlockReason.DepositFull: return "La mesa ya tiene relleno de sobra";
                case BlockReason.WrongDough: return "La masa de matcha va a la mesa de Panes";
                default: return "";
            }
        }

        public static string Advice(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Knead: return "Párate en la mesa de amasado y espera el anillo";
                case AdviceKind.TakeDough: return "Recoge la masa";
                case AdviceKind.FermentDeposit: return "Lleva la masa a la fermentadora";
                case AdviceKind.FermentWait: return "La masa fermenta sola: espera el verde";
                case AdviceKind.FermentTake: return "¡Verde! Recoge la masa";
                case AdviceKind.Shape: return "Moldea los panes en la bandeja";
                case AdviceKind.ShapeTake: return "Recoge la bandeja";
                case AdviceKind.OvenDeposit: return "Mete la bandeja al horno";
                case AdviceKind.OvenWait: return "Se hornea solo: espera el verde";
                case AdviceKind.OvenTake: return "¡Sácala antes de que se queme!";
                case AdviceKind.StockVitrina: return "Lleva los panes a la vitrina";
                case AdviceKind.TakeOrder: return "Arma el pedido en la vitrina";
                case AdviceKind.Deliver: return "Entrega en el mostrador";
                case AdviceKind.ReturnOrder: return "El cliente se fue: devuelve los panes";
                case AdviceKind.Wash: return "Friega la bandeja sucia";
                case AdviceKind.Trash: return "Tíralo a la basura";
                case AdviceKind.PickSpoiled: return "Saca lo que se echó a perder";
                case AdviceKind.Phone: return "Llama al proveedor (cuesta el doble)";
                case AdviceKind.CloseRegister: return "Párate en la caja para cerrar el día";
                case AdviceKind.WaitCustomers: return "Espera a los clientes";
                case AdviceKind.KneadMatcha: return "Amasa en el puesto de matcha";
                case AdviceKind.GriddleStart: return "Pon el relleno en la plancha";
                case AdviceKind.GriddleWait: return "Se cocina solo: espera el verde";
                case AdviceKind.GriddleTake: return "¡Saca el relleno antes de que se queme!";
                case AdviceKind.DepositFilling: return "Deja el relleno en la mesa de la Plancha";
                default: return "";
            }
        }

        // ------------------------------------------------------------------
        // Tutorial de la abuela
        // ------------------------------------------------------------------

        public const string GrandmaName = "Abuela";

        /// <summary>Lo que dice la abuela antes de empezar (el juego espera un toque entre cada página).</summary>
        public static readonly string[] GrandmaIntro =
        {
            "¡Buenos días, mi niño! Hoy me vas a ayudar en la panadería.",
            "Te voy a enseñar a hacer nuestro pan de nube, como me enseñó mi mamá.",
            "Muévete con el pulgar y quédate frente a cada mueble hasta que se llene el anillo.",
            "¡Ven, sígueme!"
        };

        /// <summary>La historia entre el tutorial y el día 1.</summary>
        public static readonly string[] Story =
        {
            "Ese día hiciste tu primer pan.",
            "Pasaron los años...",
            "La abuela ya no amasa, pero te dejó su receta y su delantal.",
            "Ahora la panadería es tuya."
        };

        /// <summary>La abuela explica cada paso con sus palabras; si no tiene una frase, se usa el consejo normal.</summary>
        public static string Grandma(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Knead: return "Primero, la masa. Párate en la mesa de amasado y espera a que se llene el anillo.";
                case AdviceKind.TakeDough: return "¡Eso es! Quédate ahí y recoge la masa.";
                case AdviceKind.FermentDeposit: return "Ahora a la fermentadora. La masa tiene que descansar.";
                case AdviceKind.FermentWait: return "Mientras descansa, crece sola. Espera a que el anillo se ponga verde.";
                case AdviceKind.FermentTake: return "¡Mira cómo creció! Sácala antes de que se pase.";
                case AdviceKind.Shape: return "A la mesa de moldeado. Dale forma a tu pan sobre la bandeja.";
                case AdviceKind.ShapeTake: return "Qué bonito te quedó. Recoge la bandeja.";
                case AdviceKind.OvenDeposit: return "Al horno, con cuidado, que quema.";
                case AdviceKind.OvenWait: return "El horno hace el resto. Espera el verde.";
                case AdviceKind.OvenTake: return "¡Ya está! Sácalo antes de que se queme.";
                case AdviceKind.StockVitrina: return "¡Huele delicioso! Ponlo en la vitrina, que se vea bonito.";
                case AdviceKind.WaitCustomers: return "Ya abrimos. Ahora esperamos al primer cliente.";
                case AdviceKind.TakeOrder: return "¡Llegó alguien! Toma su pedido de la vitrina.";
                case AdviceKind.Deliver: return "Entrégaselo en la caja, con una sonrisa.";
                case AdviceKind.Wash: return "Antes de cerrar, friega la bandeja sucia.";
                case AdviceKind.CloseRegister: return "Muy bien, mi niño. Párate en la caja para cerrar el día.";
                case AdviceKind.Trash: return "Ay, eso ya no sirve. Tíralo a la basura y probamos otra vez.";
                case AdviceKind.PickSpoiled: return "Se echó a perder. Sácalo, no pasa nada.";
                case AdviceKind.Phone: return "Si falta masa, se llama al proveedor.";
                case AdviceKind.ReturnOrder: return "Se fue... Devuelve el pan a la vitrina.";
                default: return Advice(kind);
            }
        }

        public static string PhaseName(Phase phase)
        {
            switch (phase)
            {
                case Phase.Prep: return "Preparación";
                case Phase.Open: return "Tienda abierta";
                default: return "Cierre";
            }
        }

        public static string ShopBlockText(ShopBlock block)
        {
            switch (block)
            {
                case ShopBlock.NoCredit: return "Sin crédito";
                case ShopBlock.NotEnoughCoins: return "No alcanza";
                case ShopBlock.InDebt: return "Con deuda";
                case ShopBlock.AlreadyOwned: return "Comprada";
                case ShopBlock.DailyLimit: return "Mañana";
                case ShopBlock.MissingRequirement: return "Bloqueada";
                case ShopBlock.NotEnoughStars: return "Faltan estrellas";
                default: return "";
            }
        }

        public static string NewsTitle(NewsItem news, GameConfig config, int day)
        {
            switch (news.kind)
            {
                case NewsKind.Tutorial: return "¡Bienvenido a ShokuPan!";
                case NewsKind.NewRecipe:
                    RecipeDef recipe = config.GetRecipe(news.recipeId);
                    return "Receta nueva: " + (recipe != null ? recipe.name : news.recipeId);
                case NewsKind.Vip: return "Cliente VIP";
                case NewsKind.Relief: return "Un respiro";
                default: return "Día " + day;
            }
        }

        public static string NewsBody(NewsItem news, GameConfig config)
        {
            Rules r = config.rules;
            switch (news.kind)
            {
                case NewsKind.Tutorial:
                    return "Mueve al panadero con el pulgar.\nPárate frente a una estación y espera a que el anillo se llene.\nSigue la flecha: hoy los clientes no tienen prisa.";

                case NewsKind.NewRecipe:
                    RecipeDef recipe = config.GetRecipe(news.recipeId);
                    if (recipe == null) return "";
                    string text = recipe.origin + " - Precio: " + Coins(recipe.price);
                    if (!string.IsNullOrEmpty(recipe.howTo))
                    {
                        text += "\n" + recipe.howTo;
                    }
                    else
                    {
                        IngredientDef filling = config.GetIngredient(recipe.fillingId);
                        text += filling != null ? "\nGasta: " + filling.name + " (al moldear)" : "\nSolo lleva masa";
                    }
                    return text + "\nEl primer cliente que la pida te espera sin límite.";

                case NewsKind.Vip:
                    return "Lleva corona, paga el doble y solo espera " + (int)r.vipPatience
                           + " s.\nEl primero de hoy te espera sin límite.";

                case NewsKind.Relief:
                    return "Este día se resiste. Hoy vienen " + r.reliefCustomers + " clientes menos.";

                default:
                    return news.text ?? "";
            }
        }

        public static string Coins(int amount)
        {
            return amount + (amount == 1 || amount == -1 ? " moneda" : " monedas");
        }
    }
}
