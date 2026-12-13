## 1.3.2 · 多模组兼容性修复

修复了与其他模组一起使用时，能天使可能因自定义连发间隔补丁冲突而加载失败的问题。

如果无法准确定位伤害结算的等待步骤，能天使会停用自定义连发间隔，保留游戏和其他模组的攻击节奏。已保存的间隔设置不会丢失。正常匹配时，连发间隔仍按预设生效。

## 1.3.2 · Mod compatibility fix

Fixed an issue that could prevent Exusiai from loading when another mod changed how the game handles the delay after damage.

If Exusiai cannot identify a unique delay to adjust, it now skips custom hit intervals and preserves the attack timing set by the game and other mods. Your saved settings are kept. Custom intervals still work when the patch can be applied.
