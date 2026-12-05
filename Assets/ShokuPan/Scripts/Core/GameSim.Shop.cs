using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    public enum ShopBlock
    {
        None = 0,
        NotInShop = 1,
        NoCredit = 2,           // la compra pasaría el límite del fiado
        NotEnoughCoins = 3,
        InDebt = 4,             // con deuda no se compran mejoras
        AlreadyOwned = 5,
        DailyLimit = 6,         // una mejora por día
        MissingRequirement = 7,
        NotEnoughStars = 8,
        Unavailable = 9
    }

    // El menú del cierre: ingredientes (con fiado), una mejora por día y skills con estrellas.
    public sealed partial class GameSim
    {
        /// <summary>
        /// Ingredientes que se pueden comprar para el día que viene: la masa y lo que gastan las recetas
        /// ya desbloqueadas (rellenos, matcha, rellenos de la plancha).
        /// </summary>
        public List<IngredientDef> ShopIngredients()
        {
            var list = new List<IngredientDef>();
            IngredientDef dough = Config.GetIngredient(Config.rules.doughIngredientId);
            if (dough != null) list.Add(dough);

            List<RecipeDef> recipes = Config.UnlockedRecipes(Save.day);
            for (int i = 0; i < recipes.Count; i++) Config.IngredientsOf(recipes[i], list);
            return list;
        }

        public ShopBlock CanBuyIngredient(string id)
        {
            if (Phase != Phase.Closing) return ShopBlock.NotInShop;
            IngredientDef ing = Config.GetIngredient(id);
            if (ing == null) return ShopBlock.Unavailable;
            // Fiado: se puede comprar sin monedas hasta el límite de deuda.
            if (Save.coins - ing.cost < -Config.rules.debtLimit) return ShopBlock.NoCredit;
            return ShopBlock.None;
        }

        public bool BuyIngredient(string id)
        {
            if (CanBuyIngredient(id) != ShopBlock.None) return false;
            IngredientDef ing = Config.GetIngredient(id);
            Save.coins -= ing.cost;
            Save.AddStock(id, 1);
            Emit(GameEventType.Purchased, -1, -1, -1, -1, ing.cost, 0, id);
            return true;
        }

        public List<UpgradeDef> ShopUpgrades()
        {
            var list = new List<UpgradeDef>();
            for (int i = 0; i < Config.upgrades.Count; i++)
            {
                UpgradeDef u = Config.upgrades[i];
                if (u.enabled && u.minDay <= Save.day) list.Add(u);
            }
            return list;
        }

        /// <summary>Mejoras compradas en este cierre (el GDD permite una por día).</summary>
        public int UpgradesBoughtTonight
        {
            get { return Math.Max(0, Save.upgrades.Count - NightSnapshot.upgrades.Count); }
        }

        public ShopBlock CanBuyUpgrade(string id)
        {
            if (Phase != Phase.Closing) return ShopBlock.NotInShop;
            UpgradeDef u = Config.GetUpgrade(id);
            if (u == null || !u.enabled || u.minDay > Save.day) return ShopBlock.Unavailable;
            if (Save.upgrades.Contains(id)) return ShopBlock.AlreadyOwned;
            if (!string.IsNullOrEmpty(u.requires) && !Save.upgrades.Contains(u.requires)) return ShopBlock.MissingRequirement;
            if (UpgradesBoughtTonight >= Config.rules.upgradesPerDay) return ShopBlock.DailyLimit;
            if (Save.coins < 0) return ShopBlock.InDebt;
            if (Save.coins < u.cost) return ShopBlock.NotEnoughCoins;
            return ShopBlock.None;
        }

        public bool BuyUpgrade(string id)
        {
            if (CanBuyUpgrade(id) != ShopBlock.None) return false;
            UpgradeDef u = Config.GetUpgrade(id);
            Save.coins -= u.cost;
            Save.upgrades.Add(id);
            if (u.effect == UpgradeEffect.AddTray) Save.traysTotal += u.value;
            ResetTrays();
            Emit(GameEventType.Purchased, -1, -1, -1, -1, u.cost, 0, id);
            return true;
        }

        public List<SkillDef> ShopSkills()
        {
            var list = new List<SkillDef>();
            for (int i = 0; i < Config.skills.Count; i++)
                if (Config.skills[i].enabled) list.Add(Config.skills[i]);
            return list;
        }

        public ShopBlock CanBuySkill(string id)
        {
            if (Phase != Phase.Closing) return ShopBlock.NotInShop;
            SkillDef s = Config.GetSkill(id);
            if (s == null || !s.enabled) return ShopBlock.Unavailable;
            if (Save.skills.Contains(id)) return ShopBlock.AlreadyOwned;
            if (Save.stars < s.starCost) return ShopBlock.NotEnoughStars;
            return ShopBlock.None;
        }

        public bool BuySkill(string id)
        {
            if (CanBuySkill(id) != ShopBlock.None) return false;
            SkillDef s = Config.GetSkill(id);
            Save.stars -= s.starCost;
            Save.skills.Add(id);
            Emit(GameEventType.Purchased, -1, -1, -1, -1, s.starCost, 0, id);
            return true;
        }

        /// <summary>Deshace todas las compras de este cierre: vuelve al estado con el que se abrió la tienda.</summary>
        public void ResetPurchases()
        {
            if (Phase != Phase.Closing) return;
            Save = NightSnapshot.Clone();
            ResetTrays();
        }
    }
}
