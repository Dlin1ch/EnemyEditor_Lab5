using EnemyEditor;
using System;
using System.Text.Json.Serialization; // ОБЯЗАТЕЛЬНО для [JsonInclude]

namespace Clicker
{
    public class Player
    {
        // ==================== ПОЛЯ ====================
        private int lvl;
        private BigNumber gold;
        private BigNumber damage;
        private double damageModifier;
        private BigNumber upgradeCost;
        private double upgradeModifier;
        private CCountdownTimer clickTimer;
        private double clickCooldown;
        private BigNumber upgradeCooldownCost;
        private double damageBoostTime = 0;
        private double originalDamage = 0;

        // ==================== СВОЙСТВА (С АТРИБУТАМИ) ====================

        [JsonInclude]
        public int Lvl
        {
            get { return lvl; }
            private set { lvl = value; }
        }

        [JsonInclude]
        public BigNumber Gold
        {
            get { return gold; }
            private set { gold = value; }
        }

        [JsonInclude]
        public BigNumber Damage
        {
            get { return damage; }
            private set { damage = value; }
        }

        [JsonInclude]
        public double DamageModifier
        {
            get { return damageModifier; }
            private set { damageModifier = value; }
        }

        [JsonInclude]
        public BigNumber UpgradeCost
        {
            get { return upgradeCost; }
            private set { upgradeCost = value; }
        }

        [JsonInclude]
        public double UpgradeModifier
        {
            get { return upgradeModifier; }
            private set { upgradeModifier = value; }
        }

        [JsonInclude]
        public double ClickCooldown
        {
            get { return clickCooldown; }
            private set { clickCooldown = value; }
        }

        [JsonInclude]
        public BigNumber UpgradeCooldownCost
        {
            get { return upgradeCooldownCost; }
            private set { upgradeCooldownCost = value; }
        }

        // ==================== КОНСТРУКТОР ====================

        // Пустой конструктор для JSON (обязателен!)
        public Player()
        {
            lvl = 1; 
            gold = new BigNumber("0");
            damage = new BigNumber("10");
            upgradeCost = new BigNumber("100");
            clickCooldown = 1.0;
            clickTimer = new CCountdownTimer(clickCooldown);
            upgradeCooldownCost = new BigNumber("50");
        }

        // ==================== МЕТОДЫ ====================

        public void AddGold(BigNumber amount)
        {
            gold = gold + amount;
        }

        private bool TrySpendGold(BigNumber amount)
        {
            if (gold < amount) return false;
            gold = gold - amount;
            return true;
        }

        public bool TryUpgrade()
        {
            if (!TrySpendGold(upgradeCost)) return false;
            lvl++;
            RecalculateStats();
            return true;
        }

        private void RecalculateStats()
        {
            damage = damage * damageModifier;
            upgradeCost = CalculateNextUpgradeCost();
        }

        private BigNumber CalculateNextUpgradeCost()
        {
            return upgradeCost * (upgradeModifier * lvl);
        }

        public BigNumber DealDamage()
        {
            return damage;
        }

        public void Update(double delta)
        {
            clickTimer.update(delta);

            if (damageBoostTime > 0)
            {
                damageBoostTime -= delta;
                if (damageBoostTime <= 0)
                {
                    damage = new BigNumber(originalDamage.ToString("0"));
                }
            }
        }

        public bool CanClick()
        {
            return clickTimer.isReady();
        }

        public void ResetClick()
        {
            clickTimer.reset();
        }

        public bool TryUpgradeCooldown()
        {
            if (!TrySpendGold(upgradeCooldownCost)) return false;

            clickCooldown *= 0.9;
            if (clickCooldown < 0.2) clickCooldown = 0.2;

            clickTimer = new CCountdownTimer(clickCooldown);
            upgradeCooldownCost = upgradeCooldownCost * 2.0;

            return true;
        }

        public void ApplyDamageBoost(double duration)
        {
            if (damageBoostTime <= 0)
            {
                originalDamage = double.Parse(damage.ToString());
                damage = damage * 2.0;
            }
            damageBoostTime = duration;
        }
    }
}