using System;
using System.IO;
using MysteryShop.Common;
using MysteryShop.Definitions;
using MysteryShop.State;
using UnityEngine;

namespace MysteryShop.Tests
{
    static class TestData
    {
        public static string Folder =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "prototype"));

        public static GameDefinitions Load() => GameDefinitions.LoadFromFolder(Folder);

        // 정식 1차 데이터 묶음(data/full, 36턴, docs/03 ‘데이터 묶음’)
        public static string FullFolder =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "full"));

        public static GameDefinitions LoadFull() => GameDefinitions.LoadFromFolder(FullFolder);

        // 표 하나의 내용만 고쳐서 읽는다(잘못된 데이터 테스트용).
        public static GameDefinitions LoadWith(string table, Func<string, string> edit)
        {
            return GameDefinitions.Load(name =>
            {
                string json = File.ReadAllText(Path.Combine(Folder, name + ".json"));
                return name == table ? edit(json) : json;
            });
        }

        public static GameContext NewContext()
        {
            return new GameContext(Load(), new GameState(), new MetaProgress());
        }

        public static NameTable Names(GameContext ctx) => NameTable.From(ctx.Defs);
    }
}
