using ShokuPan.Core;

namespace ShokuPan.Game
{
    /// <summary>
    /// Todos los textos del juego en un solo lugar, en español y en inglés (Loc elige cuál). Los de los
    /// datos (recetas, mejoras, días) están en GameData con su versión en inglés; aquí se leen.
    /// </summary>
    public static class Texts
    {
        static string T(string es, string en)
        {
            return Loc.T(es, en);
        }

        // ------------------------------------------------------------------
        // Datos del juego
        // ------------------------------------------------------------------

        public static string Name(RecipeDef recipe)
        {
            return recipe != null ? Loc.Pick(recipe.name, recipe.nameEn) : "";
        }

        public static string Origin(RecipeDef recipe)
        {
            return recipe != null ? Loc.Pick(recipe.origin, recipe.originEn) : "";
        }

        public static string HowTo(RecipeDef recipe)
        {
            return recipe != null ? Loc.Pick(recipe.howTo, recipe.howToEn) : "";
        }

        public static string Name(IngredientDef ingredient)
        {
            return ingredient != null ? Loc.Pick(ingredient.name, ingredient.nameEn) : "";
        }

        public static string Name(UpgradeDef upgrade)
        {
            return upgrade != null ? Loc.Pick(upgrade.name, upgrade.nameEn) : "";
        }

        public static string Description(UpgradeDef upgrade)
        {
            return upgrade != null ? Loc.Pick(upgrade.description, upgrade.descriptionEn) : "";
        }

        public static string Name(SkillDef skill)
        {
            return skill != null ? Loc.Pick(skill.name, skill.nameEn) : "";
        }

        public static string Description(SkillDef skill)
        {
            return skill != null ? Loc.Pick(skill.description, skill.descriptionEn) : "";
        }

        public static string Popup(DayDef day)
        {
            return day != null ? Loc.Pick(day.popup, day.popupEn) : "";
        }

        // ------------------------------------------------------------------
        // Cocina: por qué no se puede, qué sigue
        // ------------------------------------------------------------------

        public static string Block(BlockReason reason)
        {
            switch (reason)
            {
                case BlockReason.HandsFull: return T("Manos llenas", "Hands full");
                case BlockReason.NoIngredients: return T("Sin masa: llama al proveedor", "No dough: call the supplier");
                case BlockReason.NoCleanTray: return T("Sin bandeja limpia: friega", "No clean tray: wash one");
                case BlockReason.NoFilling: return T("Falta el relleno: llama al proveedor", "Out of filling: call the supplier");
                case BlockReason.StationBusy: return T("Ocupado", "Busy");
                case BlockReason.VitrinaFull: return T("Vitrina llena", "Display case full");
                case BlockReason.MissingBread: return T("Falta pan para el pedido", "Not enough bread for the order");
                case BlockReason.NeedOrder: return T("Arma el pedido en la vitrina", "Pick up the order at the display case");
                case BlockReason.CustomerGone: return T("El cliente se fue: devuelve los panes", "The customer left: put the bread back");
                case BlockReason.NeedDough: return T("Trae masa fermentada", "Bring risen dough");
                case BlockReason.NothingToBuy: return T("No falta nada", "Nothing to restock");
                case BlockReason.NoCredit: return T("Sin crédito", "No credit left");
                case BlockReason.RecipeLocked: return T("Esta mesa llega más adelante", "This table comes later");
                case BlockReason.NeedGriddleFilling: return T("Primero el relleno de la plancha", "Griddle filling first");
                case BlockReason.NoDoughIngredient: return T("Falta matcha: llama al proveedor", "Out of matcha: call the supplier");
                case BlockReason.DepositFull: return T("La mesa ya tiene relleno de sobra", "This table has enough filling");
                case BlockReason.WrongDough: return T("La masa de matcha va a la mesa de Panes", "Matcha dough goes to the Breads table");
                default: return "";
            }
        }

        public static string Advice(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Knead: return T("Párate en la mesa de amasado y espera", "Stand at the kneading table and wait");
                case AdviceKind.TakeDough: return T("Recoge la masa", "Pick up the dough");
                case AdviceKind.FermentDeposit: return T("Lleva la masa a la fermentadora", "Take the dough to the proofer");
                case AdviceKind.FermentWait: return T("La masa fermenta sola: espera el verde", "Dough rises on its own: wait for green");
                case AdviceKind.FermentTake: return T("¡Verde! Recoge la masa", "Green! Pick up the dough");
                case AdviceKind.Shape: return T("Moldea los panes en la bandeja", "Shape the bread on the tray");
                case AdviceKind.ShapeTake: return T("Recoge la bandeja", "Pick up the tray");
                case AdviceKind.OvenDeposit: return T("Mete la bandeja al horno", "Put the tray in the oven");
                case AdviceKind.OvenWait: return T("Se hornea solo: espera el verde", "It bakes on its own: wait for green");
                case AdviceKind.OvenTake: return T("¡Sácala antes de que se queme!", "Take it out before it burns!");
                case AdviceKind.StockVitrina: return T("Lleva los panes a la vitrina", "Take the bread to the display case");
                case AdviceKind.TakeOrder: return T("Arma el pedido en la vitrina", "Pick up the order at the display case");
                case AdviceKind.Deliver: return T("Entrega en el mostrador", "Hand it over at the counter");
                case AdviceKind.ReturnOrder: return T("El cliente se fue: devuelve los panes", "The customer left: put the bread back");
                case AdviceKind.Wash: return T("Friega la bandeja sucia", "Wash the dirty tray");
                case AdviceKind.Trash: return T("Tíralo a la basura", "Throw it in the trash");
                case AdviceKind.PickSpoiled: return T("Saca lo que se echó a perder", "Take out what got spoiled");
                case AdviceKind.Phone: return T("Llama al proveedor (cuesta el doble)", "Call the supplier (costs double)");
                case AdviceKind.CloseRegister: return T("Párate en la caja para cerrar el día", "Stand at the register to close the day");
                case AdviceKind.WaitCustomers: return T("Espera a los clientes", "Wait for customers");
                case AdviceKind.KneadMatcha: return T("Amasa en el puesto de matcha", "Knead at the matcha station");
                case AdviceKind.GriddleStart: return T("Pon el relleno en la plancha", "Put the filling on the griddle");
                case AdviceKind.GriddleWait: return T("Se cocina solo: espera el verde", "It cooks on its own: wait for green");
                case AdviceKind.GriddleTake: return T("¡Saca el relleno antes de que se queme!", "Take the filling off before it burns!");
                case AdviceKind.DepositFilling: return T("Deja el relleno en la mesa de la Plancha", "Leave the filling at the Griddle table");
                default: return "";
            }
        }

        /// <summary>Encima del mostrador cuando ya se puede cerrar el día.</summary>
        public static string CloseRegisterLabel { get { return T("Cerrar caja", "Close register"); } }

        public static string BreadLost(int amount)
        {
            return amount == 1 ? T("-1 pan", "-1 bread") : T("-" + amount + " panes", "-" + amount + " breads");
        }

        public static string TrayClean { get { return T("limpia", "clean"); } }

        // ------------------------------------------------------------------
        // Tutorial de la abuela
        // ------------------------------------------------------------------

        public static string GrandmaName { get { return T("Abuela", "Grandma"); } }

        static readonly string[] GrandmaIntroEs =
        {
            "¡Buenos días, mi niño! Hoy me vas a ayudar en la panadería.",
            "Te voy a enseñar a hacer nuestro pan de nube, como me enseñó mi mamá.",
            "Muévete con el pulgar y quédate frente a cada mueble hasta que se llene el anillo.",
            "¡Ven, sígueme!"
        };

        static readonly string[] GrandmaIntroEn =
        {
            "Good morning, sweetie! Today you're going to help me at the bakery.",
            "I'll teach you to make our cloud bread, just like my mother taught me.",
            "Move with your thumb and stand at each station until the ring fills up.",
            "Come on, follow me!"
        };

        /// <summary>Lo que dice la abuela antes de empezar (el juego espera un toque entre cada página).</summary>
        public static string[] GrandmaIntro { get { return Loc.English ? GrandmaIntroEn : GrandmaIntroEs; } }

        static readonly string[] StoryEs =
        {
            "Ese día hiciste tu primer pan.",
            "Pasaron los años...",
            "La abuela ya no amasa, pero te dejó su receta y su delantal.",
            "Ahora la panadería es tuya."
        };

        static readonly string[] StoryEn =
        {
            "That day you baked your first bread.",
            "Years went by...",
            "Grandma doesn't knead anymore, but she left you her recipe and her apron.",
            "Now the bakery is yours."
        };

        /// <summary>La historia entre el tutorial y el día 1.</summary>
        public static string[] Story { get { return Loc.English ? StoryEn : StoryEs; } }

        /// <summary>La abuela explica cada paso con sus palabras; si no tiene una frase, se usa el consejo normal.</summary>
        public static string Grandma(AdviceKind kind)
        {
            switch (kind)
            {
                case AdviceKind.Knead:
                    return T("Primero, la masa. Párate en la mesa de amasado y espera a que se llene el anillo.",
                             "First, the dough. Stand at the kneading table and wait for the ring to fill.");
                case AdviceKind.TakeDough:
                    return T("¡Eso es! Quédate ahí y recoge la masa.", "That's it! Stay there and pick up the dough.");
                case AdviceKind.FermentDeposit:
                    return T("Ahora a la fermentadora. La masa tiene que descansar.", "Now to the proofer. The dough needs to rest.");
                case AdviceKind.FermentWait:
                    return T("Mientras descansa, crece sola. Espera a que el anillo se ponga verde.",
                             "While it rests, it rises on its own. Wait for the ring to turn green.");
                case AdviceKind.FermentTake:
                    return T("¡Mira cómo creció! Sácala antes de que se pase.", "Look how it rose! Take it out before it over-proofs.");
                case AdviceKind.Shape:
                    return T("A la mesa de moldeado. Dale forma a tu pan sobre la bandeja.", "To the shaping table. Shape your bread on the tray.");
                case AdviceKind.ShapeTake:
                    return T("Qué bonito te quedó. Recoge la bandeja.", "How lovely it looks. Pick up the tray.");
                case AdviceKind.OvenDeposit:
                    return T("Al horno, con cuidado, que quema.", "Into the oven. Careful, it's hot.");
                case AdviceKind.OvenWait:
                    return T("El horno hace el resto. Espera el verde.", "The oven does the rest. Wait for green.");
                case AdviceKind.OvenTake:
                    return T("¡Ya está! Sácalo antes de que se queme.", "It's ready! Take it out before it burns.");
                case AdviceKind.StockVitrina:
                    return T("¡Huele delicioso! Ponlo en la vitrina, que se vea bonito.", "Smells delicious! Put it in the display case so it looks nice.");
                case AdviceKind.WaitCustomers:
                    return T("Ya abrimos. Ahora esperamos al primer cliente.", "We're open. Now we wait for our first customer.");
                case AdviceKind.TakeOrder:
                    return T("¡Llegó alguien! Toma su pedido de la vitrina.", "Someone's here! Get their order from the display case.");
                case AdviceKind.Deliver:
                    return T("Entrégaselo en la caja, con una sonrisa.", "Hand it over at the register, with a smile.");
                case AdviceKind.Wash:
                    return T("Antes de cerrar, friega la bandeja sucia.", "Before closing, wash the dirty tray.");
                case AdviceKind.CloseRegister:
                    return T("Muy bien, mi niño. Párate en la caja para cerrar el día.", "Well done, sweetie. Stand at the register to close the day.");
                case AdviceKind.Trash:
                    return T("Ay, eso ya no sirve. Tíralo a la basura y probamos otra vez.", "Oh dear, that's no good now. Throw it away and we'll try again.");
                case AdviceKind.PickSpoiled:
                    return T("Se echó a perder. Sácalo, no pasa nada.", "It got spoiled. Take it out, it's all right.");
                case AdviceKind.Phone:
                    return T("Si falta masa, se llama al proveedor.", "If we run out of dough, we call the supplier.");
                case AdviceKind.ReturnOrder:
                    return T("Se fue... Devuelve el pan a la vitrina.", "They left... Put the bread back in the display case.");
                default:
                    return Advice(kind);
            }
        }

        // ------------------------------------------------------------------
        // Barra de arriba y carteles
        // ------------------------------------------------------------------

        public static string PhaseName(Phase phase)
        {
            switch (phase)
            {
                case Phase.Prep: return T("Preparación", "Prep");
                case Phase.Open: return T("Tienda abierta", "Shop open");
                default: return T("Cierre", "Closing");
            }
        }

        /// <summary>El día de la barra; 0 es el tutorial de la abuela.</summary>
        public static string DayLabel(int day)
        {
            return day == 0 ? T("Con la abuela", "With Grandma") : T("Día ", "Day ") + day;
        }

        /// <summary>La línea de la fase. Sin "·": en monogram el punto medio sale alto.</summary>
        public static string PhaseLine(Phase phase, int secondsLeft, int served, int total)
        {
            switch (phase)
            {
                case Phase.Prep: return T("Preparación: abre en " + secondsLeft + " s", "Prep: opens in " + secondsLeft + " s");
                case Phase.Open: return T("Tienda abierta: clientes ", "Shop open: customers ") + served + "/" + total;
                case Phase.Cleanup: return T("Cierre: friega y cierra la caja", "Closing: wash up, close the register");
                default: return T("Cierre", "Closing");
            }
        }

        /// <summary>La línea de la fase con la abuela: sin apuro ni cuenta regresiva.</summary>
        public static string TutorialPhaseLine(Phase phase)
        {
            switch (phase)
            {
                case Phase.Prep: return T("Tu primer pan, con la abuela", "Your first bread, with Grandma");
                case Phase.Open: return T("Tienda abierta: tu primer cliente", "Shop open: your first customer");
                case Phase.Cleanup: return T("Cierre: friega y cierra la caja", "Closing: wash up, close the register");
                default: return "";
            }
        }

        public static string BannerTutorial { get { return T("Hace muchos años...", "Many years ago..."); } }

        public static string BannerDay(int day)
        {
            return T("Día ", "Day ") + day;
        }

        public static string BannerOpen { get { return T("¡Abrimos!", "We're open!"); } }

        public static string BannerClose { get { return T("¡A cerrar!", "Closing time!"); } }

        // ------------------------------------------------------------------
        // Novedades
        // ------------------------------------------------------------------

        public static string PopupOk { get { return T("¡Vamos!", "Let's go!"); } }

        public static string NewsTitle(NewsItem news, GameConfig config, int day)
        {
            switch (news.kind)
            {
                case NewsKind.Tutorial: return T("¡Bienvenido a ShokuPan!", "Welcome to ShokuPan!");
                case NewsKind.NewRecipe:
                    RecipeDef recipe = config.GetRecipe(news.recipeId);
                    return T("Receta nueva: ", "New recipe: ") + (recipe != null ? Name(recipe) : news.recipeId);
                case NewsKind.Vip: return T("Cliente VIP", "VIP customer");
                case NewsKind.Relief: return T("Un respiro", "A breather");
                default: return T("Día ", "Day ") + (news.day > 0 ? news.day : day);
            }
        }

        public static string NewsBody(NewsItem news, GameConfig config)
        {
            Rules r = config.rules;
            switch (news.kind)
            {
                case NewsKind.Tutorial:
                    return T("Mueve al panadero con el pulgar.\nPárate frente a una estación y espera a que el anillo se llene.\nSigue la flecha: hoy los clientes no tienen prisa.",
                             "Move the baker with your thumb.\nStand in front of a station and wait for the ring to fill.\nFollow the arrow: customers are in no hurry today.");

                case NewsKind.NewRecipe:
                    RecipeDef recipe = config.GetRecipe(news.recipeId);
                    if (recipe == null) return "";
                    string text = Origin(recipe) + T(" - Precio: ", " - Price: ") + Coins(recipe.price);
                    string howTo = HowTo(recipe);
                    if (!string.IsNullOrEmpty(howTo))
                    {
                        text += "\n" + howTo;
                    }
                    else
                    {
                        IngredientDef filling = config.GetIngredient(recipe.fillingId);
                        text += filling != null
                            ? T("\nGasta: ", "\nUses: ") + Name(filling) + T(" (al moldear)", " (when shaping)")
                            : T("\nSolo lleva masa", "\nJust dough");
                    }
                    return text + T("\nEl primer cliente que la pida te espera sin límite.",
                                    "\nThe first customer who orders it waits as long as it takes.");

                case NewsKind.Vip:
                    return T("Lleva corona, paga el doble y solo espera " + (int)r.vipPatience + " s.\nEl primero de hoy te espera sin límite.",
                             "Wears a crown, pays double and only waits " + (int)r.vipPatience + " s.\nToday's first one waits as long as it takes.");

                case NewsKind.Relief:
                    return T("Este día se resiste. Hoy vienen " + r.reliefCustomers + " clientes menos.",
                             "This day is a tough one. " + r.reliefCustomers + " fewer customers come today.");

                default:
                {
                    // El aviso del día, en el idioma de ahora (la simulación guarda el texto en español).
                    DayDef day = news.day > 0 ? config.GetDay(news.day) : null;
                    if (day != null && day.day == news.day && !string.IsNullOrEmpty(day.popup)) return Popup(day);
                    return news.text ?? "";
                }
            }
        }

        public static string Coins(int amount)
        {
            bool one = amount == 1 || amount == -1;
            return amount + (one ? T(" moneda", " coin") : T(" monedas", " coins"));
        }

        // ------------------------------------------------------------------
        // Cierre: resultado del día, día perdido y tienda
        // ------------------------------------------------------------------

        public static string ToShop { get { return T("Compras para mañana", "Shop for tomorrow"); } }
        public static string Undo { get { return T("Deshacer", "Undo"); } }
        public static string Retry { get { return T("Volver al cierre de anoche", "Back to last night's closing"); } }

        public static string OpenDay(int day)
        {
            return T("Abrir el día ", "Open day ") + day;
        }

        public static string DayPassed(int day)
        {
            return T("Día " + day + " superado", "Day " + day + " cleared");
        }

        public static string Earnings(int amount)
        {
            return T("Ganancia del día: ", "Today's earnings: ") + amount;
        }

        public static string Served { get { return T("Clientes atendidos", "Customers served"); } }
        public static string Sales { get { return T("Ventas", "Sales"); } }
        public static string Tips { get { return T("Propinas", "Tips"); } }

        public static string LostCustomers(int lost)
        {
            return T("Clientes perdidos (", "Customers lost (") + lost + ")";
        }

        public static string StarBonus { get { return T("Bono por 3 estrellas", "3-star bonus"); } }

        public static string UrgentSpend(int amount)
        {
            return T("Compras urgentes por teléfono: -", "Urgent phone orders: -") + amount + ". ";
        }

        public static string Leftover(int breads)
        {
            return breads == 1
                ? T("Sobró 1 pan (no se guarda).", "1 bread left over (it doesn't keep).")
                : T("Sobraron " + breads + " panes (no se guardan).", breads + " breads left over (they don't keep).");
        }

        public static string DayLost { get { return T("Día perdido", "Day lost"); } }

        public static string FailedBody(int lost)
        {
            string walked = lost == 1
                ? T("Se fue 1 cliente.", "1 customer walked out.")
                : T("Se fueron " + lost + " clientes.", lost + " customers walked out.");
            return walked + T("\n\nVuelves al cierre de anoche, con las monedas de entonces, para comprar distinto.",
                              "\n\nYou go back to last night's closing, with the coins you had then, to shop differently.");
        }

        public static string ReliefNext(int fewer)
        {
            return fewer == 1
                ? T("\n\nEl próximo intento trae 1 cliente menos.", "\n\nThe next try brings 1 fewer customer.")
                : T("\n\nEl próximo intento trae " + fewer + " clientes menos.", "\n\nThe next try brings " + fewer + " fewer customers.");
        }

        public static string ShopTitle(int day)
        {
            return T("Compras para el día ", "Shopping for day ") + day;
        }

        public static string Debt(int owed)
        {
            return T("Debes " + owed + ". Las ventas pagan la deuda primero; con deuda no hay mejoras.",
                     "You owe " + owed + ". Sales pay it off first; no upgrades while in debt.");
        }

        public static string Credit(int limit)
        {
            return T("Puedes fiar ingredientes hasta " + limit + " monedas de deuda.",
                     "Ingredients on credit: up to " + limit + " coins of debt.");
        }

        public static string IngredientsHeader(int breadsPerDough)
        {
            return T("Ingredientes (cada uno rinde " + breadsPerDough + " panes)", "Ingredients (each makes " + breadsPerDough + " breads)");
        }

        public static string UpgradesHeader(bool boughtToday)
        {
            return boughtToday
                ? T("Mejoras (ya compraste la de hoy)", "Upgrades (you bought today's)")
                : T("Mejoras (una por día, llega mañana)", "Upgrades (one a day, arrives tomorrow)");
        }

        public static string SkillsHeader { get { return T("Habilidades del panadero (con estrellas)", "Baker skills (paid with stars)"); } }

        public static string InStock(int count)
        {
            return T("Tienes ", "You have ") + count;
        }

        public static string NewUpgrade { get { return T("¡Mejora nueva!", "New upgrade!"); } }
        public static string NewSkill { get { return T("¡Habilidad nueva!", "New skill!"); } }

        public static string ShopBlockText(ShopBlock block)
        {
            switch (block)
            {
                case ShopBlock.NoCredit: return T("Sin crédito", "No credit");
                case ShopBlock.NotEnoughCoins: return T("No alcanza", "Can't afford");
                case ShopBlock.InDebt: return T("Con deuda", "In debt");
                case ShopBlock.AlreadyOwned: return T("Comprada", "Owned");
                case ShopBlock.DailyLimit: return T("Mañana", "Tomorrow");
                case ShopBlock.MissingRequirement: return T("Bloqueada", "Locked");
                case ShopBlock.NotEnoughStars: return T("Faltan estrellas", "Need stars");
                default: return "";
            }
        }

        // ------------------------------------------------------------------
        // Ajustes
        // ------------------------------------------------------------------

        public static string SettingsTitle { get { return T("Ajustes", "Settings"); } }
        public static string Music { get { return T("Música", "Music"); } }
        public static string Sounds { get { return T("Efectos", "Sound effects"); } }
        public static string Vibration { get { return T("Vibración", "Vibration"); } }
        public static string LanguageLabel { get { return T("Idioma", "Language"); } }
        public static string On { get { return T("Sí", "On"); } }
        public static string Off { get { return T("No", "Off"); } }
        public static string Done { get { return T("Listo", "Done"); } }
    }
}
