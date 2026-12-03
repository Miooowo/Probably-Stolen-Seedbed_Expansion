using System;
using System.Collections.Generic;
using MidnightPawn.Game;
using UnityEngine;

namespace Lewd_Meme_Seedbed_Expansion
{
    static class ElectronicMaiden
    {
        public const string Marker = "ELECTRONIC_MAIDEN";
        const string Parts = "ELECTRONIC_MAIDEN_PARTS";
        const string Cores = "ELECTRONIC_MAIDEN_CORES";
        const string Tick = "ELECTRONIC_MAIDEN_TICK";
        const string TentacleBodyId = "tentacle_body";
        static readonly Func<GameItem, GameInventory, bool> OutputAcceptsFunc = OutputAccepts;

        // 抓获改造体时挂上标记 + 喂食回调。不再造容器窗口（产出改到巢穴产出区）。
        public static void Setup(GameItem maiden)
        {
            if (maiden == null)
            {
                return;
            }

            maiden.EnableTag(Marker);
            Bind(maiden);
            ElectronicMaidenBadge.Refresh(maiden as GameItemElement);
        }

        public static void OnLoad(GameItem item)
        {
            if (item == null)
            {
                return;
            }

            if (item.IsTag(Marker))
            {
                Bind(item);
                ElectronicMaidenBadge.Refresh(item as GameItemElement);
            }

            if (item.identifier == TentacleBodyId)
            {
                AllowOutputGrids(TentacleBody.GridsOf(item));
            }
        }

        public static void AllowOutputGrids(List<GameGridInventory> grids)
        {
            if (grids == null)
            {
                return;
            }

            EnsureOutputAccepts(TentacleBody.OutputOf(grids));
        }

        public static void EnsureOutputAccepts(GameGridInventory output)
        {
            if (output == null || output.mayInventoryAddItemFunc == null)
            {
                return;
            }

            output.mayInventoryAddItemFunc = MaidenOutput.CombineUnique(output.mayInventoryAddItemFunc, OutputAcceptsFunc);
        }

        public static void AttachAllOutputs()
        {
            try
            {
                List<GameItem> bodies = TentacleBody.InstancesSnapshot();
                if (bodies == null)
                {
                    return;
                }

                for (int i = 0; i < bodies.Count; i++)
                {
                    GameItem body = bodies[i];
                    if (body == null)
                    {
                        continue;
                    }

                    AllowOutputGrids(TentacleBody.GridsOf(body));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 挂载触手本体产出区白名单失败: " + ex.Message);
            }
        }

        public static void DetachAllOutputs()
        {
            try
            {
                List<GameItem> bodies = TentacleBody.InstancesSnapshot();
                if (bodies == null)
                {
                    return;
                }

                for (int i = 0; i < bodies.Count; i++)
                {
                    GameItem body = bodies[i];
                    if (body == null)
                    {
                        continue;
                    }

                    List<GameGridInventory> grids = TentacleBody.GridsOf(body);
                    if (grids == null)
                    {
                        continue;
                    }

                    GameGridInventory output = TentacleBody.OutputOf(grids);
                    if (output == null || output.mayInventoryAddItemFunc == null)
                    {
                        continue;
                    }

                    output.mayInventoryAddItemFunc = MaidenOutput.RemoveHandler(output.mayInventoryAddItemFunc, OutputAcceptsFunc);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 卸载触手本体产出区白名单失败: " + ex.Message);
            }
        }

        static bool OutputAccepts(GameItem item, GameInventory _)
        {
            return item != null && MaidenOutput.IsOutputItemId(item.identifier);
        }

        // 每夜结算（由 TentacleBody.NightlyTick 后置调用）：梯度式产出模组到巢穴产出区。
        public static void Settle(GameItem maiden, GameGridInventory output)
        {
            if (maiden == null || output == null || !maiden.IsTag(Marker))
            {
                return;
            }

            int prevTick = Read(maiden, Tick);
            int candidateTick = prevTick + 1;
            List<string> due = MaidenOutput.Due(Read(maiden, Parts), Read(maiden, Cores), candidateTick);
            int placed = 0;

            for (int i = 0; i < due.Count; i++)
            {
                string id = due[i];
                try
                {
                    GameItem made = DirectoryMaster.Item(id, true);
                    if (made == null)
                    {
                        Debug.LogWarning("[苗床顾客侵蚀] 电子苗床产出创建失败（返回空）: " + id);
                        continue;
                    }

                    try
                    {
                        ModHelper.SetItemOwnerShip(made, true);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[苗床顾客侵蚀] 设置电子苗床产出归属失败: " + ex.Message);
                    }

                    EnsureOutputAccepts(output);
                    if (TentacleBody.PlaceInto(output, made))
                    {
                        placed++;
                        Debug.Log("[苗床顾客侵蚀] 电子苗床产出 " + id);
                    }
                    else
                    {
                        string where = ItemDelivery.TryDeliver(made);
                        if (where != null)
                        {
                            placed++;
                            Debug.Log("[苗床顾客侵蚀] 电子苗床产出 " + id + "（产出区已满，已送往" + where + "）");
                        }
                        else
                        {
                            Debug.LogWarning("[苗床顾客侵蚀] 电子苗床产出无处安放，已丢弃: " + id);
                            made.Destroy();
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[苗床顾客侵蚀] 电子苗床产出失败: " + ex.Message);
                }
            }

            int nextTick = MaidenOutput.NextTick(prevTick, due.Count, placed);
            if (nextTick != prevTick)
            {
                maiden.ModifyTag(Tick, s =>
                {
                    s.Enable();
                    s.SetInt(nextTick);
                }, false);
            }
            else if (due.Count > 0)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 电子苗床本夜所有产出均无处安放，保留结算周期以便下夜重试");
            }
        }

        public static int PartsOf(GameItem item)
        {
            return Read(item, Parts);
        }

        public static int CoresOf(GameItem item)
        {
            return Read(item, Cores);
        }

        public static bool CanFeed(GameItem dragged, GameItem maiden)
        {
            if (dragged == null || maiden == null || !maiden.IsTag(Marker))
            {
                return false;
            }

            try
            {
                if (!GeneralHelper.IsItemOwned(dragged) || !GeneralHelper.IsItemOwned(maiden))
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }

            return MaidenOutput.CanAcceptFeed(dragged.identifier, Read(maiden, Parts), Read(maiden, Cores));
        }

        static void Bind(GameItem maiden)
        {
            maiden.mayItemTargetThisFunc = CanFeed;
            maiden.canItemTargetThisFunc = CanFeed;
            maiden.onItemTargetThisFunc = Consume;
        }

        static void Consume(GameItem dragged, GameItem maiden)
        {
            if (!CanFeed(dragged, maiden))
            {
                return;
            }

            string tag = dragged.identifier == MaidenOutput.ElectronicId ? Parts : Cores;
            Add(maiden, tag);

            try
            {
                dragged.Destroy();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[苗床顾客侵蚀] 喂养消耗失败: " + ex.Message);
            }
        }

        static int Read(GameItem item, string tag)
        {
            if (item == null || !item.IsTag(tag))
            {
                return 0;
            }

            TagState state = item.GetTagReadonly(tag);
            return state == null ? 0 : state.GetInt();
        }

        static void Add(GameItem item, string tag)
        {
            int next = Read(item, tag) + 1;
            item.ModifyTag(tag, state =>
            {
                state.Enable();
                state.SetInt(next);
            }, false);
            Debug.Log("[苗床顾客侵蚀] 电子苗床喂养 " + tag + " " + next);
        }
    }
}
