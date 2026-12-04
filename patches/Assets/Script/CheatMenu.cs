using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Mono.Data.Sqlite;

/// <summary>
/// 凡人修仙传 FanRen —— 内置悬浮面板修改器
/// 功能：无限资源 / 角色无敌 / 一击必杀 / 快速升级
/// 用法：把本文件放到 Assets/Script/ 下即可，无需手动挂到场景（自动初始化）。
/// 面板默认隐藏，游戏中点击左上角「修改器」按钮展开；再次点击收起。
/// 仅用于个人单机学习娱乐，请勿用于商业或分发。
/// </summary>
public class CheatMenu : MonoBehaviour
{
    private static CheatMenu instance;

    // 面板状态
    private bool showPanel = false;
    private bool showHelp = false;
    private string statusText = "就绪";
    private Vector2 scrollPos;

    // 修改器开关（对应四项功能）
    private bool infiniteRes = false;
    private bool godMode = false;
    private bool oneHitKill = false;
    private bool fastLevel = false;

    // 定时刷新（秒）：无敌/一击必杀用定时回写，避免升级时被覆盖
    private float applyTimer = 0f;
    private const float ApplyInterval = 1.0f;

    // 主角 roleId
    private const int HERO_ID = 1;

    // GUI 样式
    private GUIStyle boxStyle;
    private GUIStyle btnStyle;
    private GUIStyle titleStyle;
    private GUIStyle smallStyle;
    private Texture2D panelTex;
    private Texture2D btnTex;
    private bool stylesReady = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("[CheatMenu]");
        UnityEngine.Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<CheatMenu>();
        Debug.Log("[CheatMenu] 悬浮修改器已加载");
    }

    private void Awake()
    {
        instance = this;
        // 确保数据库已连接
        try { MyDBManager.GetInstance().ConnDB(); }
        catch (Exception e) { Debug.LogWarning("[CheatMenu] 数据库连接失败: " + e.Message); }
    }

    private void InitStyles()
    {
        if (stylesReady) return;
        panelTex = MakeTex(new Color(0.08f, 0.06f, 0.12f, 0.92f));
        btnTex = MakeTex(new Color(0.35f, 0.22f, 0.55f, 0.95f));

        boxStyle = new GUIStyle(GUI.skin.box);
        boxStyle.normal.background = panelTex;
        boxStyle.padding = new RectOffset(10, 10, 8, 8);
        boxStyle.margin = new RectOffset(0, 0, 0, 0);

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 16;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);
        titleStyle.alignment = TextAnchor.MiddleCenter;

        btnStyle = new GUIStyle(GUI.skin.button);
        btnStyle.normal.background = btnTex;
        btnStyle.fontSize = 13;
        btnStyle.normal.textColor = Color.white;
        btnStyle.hover.textColor = new Color(1f, 0.9f, 0.6f);
        btnStyle.fixedHeight = 34;

        smallStyle = new GUIStyle(GUI.skin.label);
        smallStyle.fontSize = 11;
        smallStyle.normal.textColor = new Color(0.8f, 0.8f, 0.85f);
        smallStyle.wordWrap = true;

        stylesReady = true;
    }

    private Texture2D MakeTex(Color color)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, color);
        tex.Apply();
        return tex;
    }

    private void Update()
    {
        if (!godMode && !oneHitKill && !fastLevel && !infiniteRes) return;
        applyTimer += Time.unscaledDeltaTime;
        if (applyTimer < ApplyInterval) return;
        applyTimer = 0f;

        // 持续回写，防止游戏内数值刷新覆盖
        if (godMode) ApplyGodMode();
        if (oneHitKill) ApplyOneHitKill();
        if (infiniteRes) ApplyInfiniteRes();
    }

    private void OnGUI()
    {
        InitStyles();

        // 左上角入口按钮（常驻）
        if (GUI.Button(new Rect(10, 10, 110, 34), showPanel ? "✕ 收起" : "⚙ 修改器", btnStyle))
        {
            showPanel = !showPanel;
        }

        if (!showPanel) return;

        float panelW = 320f;
        float panelH = showHelp ? 470f : 400f;
        // 移动端安全区适配
        float x = 10f + Screen.safeArea.xMin;
        float y = 52f + Screen.safeArea.yMin;

        GUI.Box(new Rect(x, y, panelW, panelH), GUIContent.none, boxStyle);

        GUILayout.BeginArea(new Rect(x + 10, y + 8, panelW - 20, panelH - 16));
        {
            GUILayout.Label("凡人修仙传 · 修改器", titleStyle);
            GUILayout.Space(4);

            scrollPos = GUILayout.BeginScrollView(scrollPos, false, false);
            {
                infiniteRes = GUILayout.Toggle(infiniteRes, "  无限资源（全部道具 999999）", btnStyle, GUILayout.Height(34));
                GUILayout.Space(3);
                godMode = GUILayout.Toggle(godMode, "  角色无敌（HP/防御拉满）", btnStyle, GUILayout.Height(34));
                GUILayout.Space(3);
                oneHitKill = GUILayout.Toggle(oneHitKill, "  一击必杀（攻击力拉满）", btnStyle, GUILayout.Height(34));
                GUILayout.Space(3);
                fastLevel = GUILayout.Toggle(fastLevel, "  快速升级（全属性+任务全通）", btnStyle, GUILayout.Height(34));

                GUILayout.Space(8);
                if (GUILayout.Button("立即应用全部", btnStyle))
                {
                    ApplyAll();
                    statusText = "已应用全部修改";
                }
                GUILayout.Space(4);
                if (GUILayout.Button("恢复原始数值", btnStyle))
                {
                    RestoreAll();
                    statusText = "已恢复（重启游戏生效）";
                }

                GUILayout.Space(6);
                showHelp = GUILayout.Toggle(showHelp, "  显示说明", btnStyle, GUILayout.Height(30));
                if (showHelp)
                {
                    GUILayout.Space(4);
                    GUILayout.Label(
                        "说明：\n" +
                        "· 无限资源：把所有道具数量改为 999999。\n" +
                        "· 角色无敌：主角 HP/上限/防御设为极大值，每秒回写。\n" +
                        "· 一击必杀：主角攻击力设为极大值，每秒回写。\n" +
                        "· 快速升级：主角所有数值列拉满，并把进行中任务置为完成。\n" +
                        "· 恢复：删除本地数据库并重启即可彻底还原。\n" +
                        "· 修改器仅作用于本机单机存档。", smallStyle);
                }
            }
            GUILayout.EndScrollView();

            GUILayout.FlexibleSpace();
            GUILayout.Label("状态: " + statusText, smallStyle);
        }
        GUILayout.EndArea();
    }

    private void ApplyAll()
    {
        if (infiniteRes) ApplyInfiniteRes();
        if (godMode) ApplyGodMode();
        if (oneHitKill) ApplyOneHitKill();
        if (fastLevel) ApplyFastLevel();
        Debug.Log("[CheatMenu] 应用全部修改完成");
    }

    // —— 无限资源：遍历 items_r 所有道具，把主角背包里每个道具数量设为 999999 ——
    private void ApplyInfiniteRes()
    {
        try
        {
            var conn = GetConnection();
            if (conn == null) return;

            // 先取出所有道具 id
            var ids = new List<int>();
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "select itemId from items_r";
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read()) ids.Add(Convert.ToInt32(r["itemId"]));
                }
            }

            using (var cmd = conn.CreateCommand())
            {
                foreach (var id in ids)
                {
                    // 有则更新，无则插入（用 Insert or Replace 兼容两种写法）
                    cmd.CommandText =
                        "update role_bag_rw set itemCount=999999 where itemId=" + id + "; " +
                        "insert into role_bag_rw (roleId, itemId, itemCount) " +
                        "select " + HERO_ID + ", " + id + ", 999999 " +
                        "where not exists (select 1 from role_bag_rw where itemId=" + id + ");";
                    cmd.ExecuteNonQuery();
                }
            }
            statusText = "资源已无限";
        }
        catch (Exception e)
        {
            statusText = "资源修改失败: " + e.Message;
            Debug.LogWarning("[CheatMenu] " + statusText);
        }
    }

    // —— 角色无敌：把主角 HP/上限/防御 设为极大值 ——
    private void ApplyGodMode()
    {
        try
        {
            var conn = GetConnection();
            if (conn == null) return;

            // 用通用列名探测，兼容 attack/defense 或 gongJiLi/fangYuLi 不同版本
            string colHp = FindColumn(conn, "role_info_rw", "hp") ?? "hp";
            string colMaxHp = FindColumn(conn, "role_info_rw", "maxHp") ?? "maxHp";
            string colDef = FindColumn(conn, "role_info_rw", "defense")
                            ?? FindColumn(conn, "role_info_rw", "fangYuLi") ?? "defense";

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText =
                    "update role_info_rw set " +
                    colHp + "=99999999, " +
                    colMaxHp + "=99999999, " +
                    colDef + "=99999999 " +
                    "where roleId=" + HERO_ID;
                cmd.ExecuteNonQuery();
            }
            statusText = "无敌已开启";
        }
        catch (Exception e)
        {
            statusText = "无敌失败: " + e.Message;
            Debug.LogWarning("[CheatMenu] " + statusText);
        }
    }

    // —— 一击必杀：攻击力拉满 ——
    private void ApplyOneHitKill()
    {
        try
        {
            var conn = GetConnection();
            if (conn == null) return;

            string colAtk = FindColumn(conn, "role_info_rw", "attack")
                            ?? FindColumn(conn, "role_info_rw", "gongJiLi") ?? "attack";

            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "update role_info_rw set " + colAtk + "=99999999 where roleId=" + HERO_ID;
                cmd.ExecuteNonQuery();
            }
            statusText = "一击必杀已开启";
        }
        catch (Exception e)
        {
            statusText = "一击必杀失败: " + e.Message;
            Debug.LogWarning("[CheatMenu] " + statusText);
        }
    }

    // —— 快速升级：主角所有数值列拉满 + 进行中任务置为完成 ——
    private void ApplyFastLevel()
    {
        try
        {
            var conn = GetConnection();
            if (conn == null) return;

            // 1) 主角所有整数数值列设为 99999999（跳过 roleId 与文本列）
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "select * from role_info_rw where roleId=" + HERO_ID;
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        var sets = new List<string>();
                        for (int i = 0; i < r.FieldCount; i++)
                        {
                            string name = r.GetName(i);
                            if (name == "roleId") continue;
                            Type ft = r.GetFieldType(i);
                            if (ft == typeof(int) || ft == typeof(long) || ft == typeof(short)
                                || ft == typeof(float) || ft == typeof(double) || ft == typeof(decimal))
                            {
                                sets.Add(name + "=99999999");
                            }
                        }
                        if (sets.Count > 0)
                        {
                            using (var cmd2 = conn.CreateCommand())
                            {
                                cmd2.CommandText = "update role_info_rw set " + string.Join(",", sets.ToArray())
                                                   + " where roleId=" + HERO_ID;
                                cmd2.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }

            // 2) 所有进行中任务置为完成（taskState=2 通常代表已完成）
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "update role_tasks_rw set taskState=2 where taskState=1";
                cmd.ExecuteNonQuery();
            }

            statusText = "已快速升级";
        }
        catch (Exception e)
        {
            statusText = "快速升级失败: " + e.Message;
            Debug.LogWarning("[CheatMenu] " + statusText);
        }
    }

    // —— 恢复：清空可写表，等同新游戏 ——
    private void RestoreAll()
    {
        try
        {
            MyDBManager.GetInstance().DeleteAllRWGameData();
            infiniteRes = godMode = oneHitKill = fastLevel = false;
            statusText = "已清空存档，请重启游戏";
        }
        catch (Exception e)
        {
            statusText = "恢复失败: " + e.Message;
            Debug.LogWarning("[CheatMenu] " + statusText);
        }
    }

    // 通过反射拿到 MyDBManager 的私有连接，避免改动原脚本
    private SqliteConnection GetConnection()
    {
        try
        {
            var mgr = MyDBManager.GetInstance();
            if (!mgr.IsConnected()) mgr.ConnDB();
            var field = typeof(MyDBManager).GetField("mSqliteConnection",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null) return null;
            return field.GetValue(mgr) as SqliteConnection;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CheatMenu] 获取数据库连接失败: " + e.Message);
            return null;
        }
    }

    // 探测表中是否存在某列，返回实际列名（不存在返回 null）
    private string FindColumn(SqliteConnection conn, string table, string colName)
    {
        try
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(" + table + ")";
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string name = Convert.ToString(r["name"]);
                        if (string.Equals(name, colName, StringComparison.OrdinalIgnoreCase))
                            return name;
                    }
                }
            }
        }
        catch { }
        return null;
    }
}
