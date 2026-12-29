using System.Globalization;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class TrackBuilder
{
    const float S = 160f / 1344f;

    const string Outer = "111,299 106,326 106,516 115,555 137,597 164,626 188,643 236,662 270,667 1083,666 1126,656 1145,648 1174,630 1197,608 1213,586 1227,558 1233,538 1237,513 1237,347 1234,324 1226,298 1214,275 1197,253 1182,239 1154,221 1119,209 1100,206 1057,209 1029,218 1001,234 929,296 901,305 875,302 857,292 846,281 836,265 832,252 822,181 810,151 797,131 781,114 761,99 738,88 698,78 550,78 537,80 497,94 479,105 458,125 440,155 432,181 431,217 435,236 454,274 476,296 500,313 513,329 519,345 518,365 511,381 495,397 479,405 467,408 440,408 408,394 388,370 348,279 329,247 307,226 286,214 266,207 243,203 217,204 190,211 169,221 149,236 132,255 117,282";
    const string Inner = "176,324 185,299 203,281 229,272 255,276 266,283 285,305 329,404 345,426 365,445 399,465 436,475 475,475 508,466 543,446 567,421 585,384 589,364 589,340 583,314 570,288 555,271 510,233 501,217 499,194 507,172 518,160 544,147 576,145 703,147 730,160 743,172 753,190 759,215 765,267 774,294 785,314 816,347 856,367 879,372 903,373 925,370 950,362 984,342 1044,288 1066,277 1080,274 1106,275 1119,279 1140,292 1158,314 1168,345 1168,513 1156,548 1135,573 1110,589 1081,597 1023,595 943,555 905,545 503,545 467,554 379,596 367,598 256,596 231,588 208,573 187,549 178,528 174,502 174,337";
    const string PitWall = "507,574 902,574 902,587 507,587";
    const string Fence = "50,380 50,300 52,240 65,215 90,185 115,165 150,148 200,137 250,135 290,142 300,150 320,168 352,204 376,252 396,300 416,340 440,366 455,374 470,372 481,360 481,344 468,326 448,308 428,292 412,276 396,256 386,228 380,200 378,176 372,150 378,120 400,82 440,45 480,28 530,24 780,24 820,35 858,58 878,90 886,128 870,145 865,210 875,258 900,270 930,260 975,215 1010,163 1040,145 1080,132 1100,128 1150,134 1200,150 1240,175 1270,205 1290,240 1300,280 1302,335 1297,375 1295,412 1282,440 1284,540 1275,590 1255,635 1225,675 1180,702 1130,715 1085,725 1040,722 1000,715 950,688 390,688 345,705 300,722 260,727 205,722 155,710 105,690 65,655 42,610 36,565 36,480 50,450";
    const string Obstacles = "362,537 356,539 351,548 353,554 362,559 368,557 373,548 371,542|392,531 388,532 383,540 384,544 392,549 396,548 401,540 400,536|298,517 297,560 300,554 333,554 335,561 335,517|1080,496 1053,520 1053,530 1059,527 1078,547 1078,555 1079,548 1099,529 1105,530 1105,521|596,495 593,494 583,500 585,511 596,507|978,492 967,507 967,523 984,529 990,535 1009,540 1011,544 1019,534 1020,513 1007,509 1006,506 999,505 997,501|260,491 235,516 235,525 244,526 261,543 262,549 262,541 281,522 287,525 286,514|592,541 911,542 942,550 942,478 868,476 867,457 724,456 721,476 632,476 629,479 629,509|1092,452 1092,490 1126,489 1130,497 1130,452|643,443 639,444 634,452 635,456 643,461 647,460 652,452 651,448|216,439 215,484 217,478 252,478 254,484 253,439|1093,395 1092,436 1128,434 1130,441 1130,396|676,384 663,388 656,395 652,408 656,421 663,428 676,432 689,428 696,421 700,408 696,395 689,388|215,383 215,422 253,422 253,383|1094,320 1081,324 1074,331 1070,344 1074,357 1081,364 1094,368 1107,364 1114,357 1118,344 1114,331 1107,324|1112,305 1083,302 1059,312 1009,357 971,386 969,392 995,374 1065,313 1083,306 1102,306 1121,315 1138,339 1144,363 1144,493 1138,517 1128,535 1108,554 1074,566 1019,565 949,534 951,539 1018,569 1061,571 1098,564 1114,555 1131,538 1143,515 1148,495 1148,362 1136,326 1125,313|714,263 716,314 720,319 720,328 725,333 725,342 729,345 731,356 738,359 739,367 747,371 749,379 757,381 760,390 766,390 771,399 778,399 780,405 789,407 793,414 803,415 809,420 816,420 819,424 843,426 847,429 892,430 897,426 906,427 910,424 920,424 924,420 933,420 938,415 947,415 952,408 963,406 963,393 954,391 950,397 929,402 924,407 913,407 910,411 902,409 884,413 855,414 806,402 803,397 793,395 788,389 781,389 777,381 771,381 767,373 760,371 758,363 751,362 751,353 745,349 744,341 737,336 727,301 725,264 722,261|906,231 902,232 897,240 898,244 906,249 910,248 915,240 914,236|632,227 624,230 619,240 622,248 632,253 640,250 645,240 642,232|885,221 881,222 876,230 877,234 885,239 889,238 894,230 893,226|597,186 585,190 580,195 576,207 580,219 585,224 597,228 609,224 614,219 618,207 614,195 609,190|720,190 703,177 685,173 563,174 550,179 539,190 535,200 538,218 555,236 591,262 614,287 625,305 638,345 639,383 626,427 600,462 587,474 560,491 512,508 486,512 428,509 387,497 350,476 322,448 303,419 256,311 248,304 237,300 225,301 215,306 201,326 196,350 196,488 203,518 213,537 228,553 262,570 296,574 390,572 462,538 485,531 589,530 589,526 482,527 459,535 444,545 429,549 427,553 410,558 405,563 383,569 280,569 242,557 216,534 207,517 201,495 200,352 205,327 210,317 225,305 241,305 255,316 306,432 337,470 367,492 402,507 438,515 466,518 518,511 567,492 609,459 633,421 643,380 640,335 624,295 596,261 545,221 539,210 541,194 552,183 567,178 696,179 710,186 722,201 728,223 728,245 731,247 731,217";
    const string Points = "330,632 186,599 140,466 142,321 249,239 326,314 413,434 512,426 553,339 488,260 467,184 555,112 686,112 786,183 801,267 892,339 981,298 1068,242 1160,265 1201,337 1203,486 1152,603 1040,632";

    [MenuItem("Tools/Build Track")]
    static void Build()
    {
        int aiLayer = LayerMask.NameToLayer("AIWall");
        if (aiLayer < 0)
        {
            Debug.LogError("Create a layer named AIWall first (Tags and Layers).");
            return;
        }

        Material groundMat = null;
        GameObject old = GameObject.Find("Track");
        if (old != null)
        {
            Transform oldGround = old.transform.Find("Ground");
            if (oldGround != null) groundMat = oldGround.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(old);
        }

        Transform root = new GameObject("Track").transform;

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Quad);
        ground.name = "Ground";
        ground.transform.SetParent(root);
        ground.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        ground.transform.localScale = new Vector3(160f, 90f, 1f);
        if (groundMat != null) ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;

        Transform roadWalls = new GameObject("RoadWalls").transform;
        roadWalls.SetParent(root);
        AddWalls(Outer, roadWalls, aiLayer);
        AddWalls(Inner, roadWalls, aiLayer);

        Transform solidWalls = new GameObject("SolidWalls").transform;
        solidWalls.SetParent(root);
        AddWalls(Fence, solidWalls, 0);
        AddWalls(PitWall, solidWalls, 0);

        Transform obstacles = new GameObject("Obstacles").transform;
        obstacles.SetParent(root);
        foreach (string shape in Obstacles.Split('|'))
            AddWalls(shape, obstacles, 0);

        RoadArea area = root.gameObject.AddComponent<RoadArea>();
        area.outer = ToXZ(Parse(Outer));
        area.inner = ToXZ(Parse(Inner));

        Transform wpRoot = new GameObject("Waypoints").transform;
        wpRoot.SetParent(root);
        Vector3[] wps = Parse(Points);
        for (int i = 0; i < wps.Length; i++)
        {
            Transform wp = new GameObject("WP_" + i.ToString("00")).transform;
            wp.SetParent(wpRoot);
            wp.position = wps[i];
        }

        NavMeshSurface surface = root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        Debug.Log("Track built. Select Track and press Bake on the NavMesh Surface.");

        EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
    }

    public static void AddWalls(string data, Transform parent, int layer)
    {
        Vector3[] p = Parse(data);
        for (int i = 0; i < p.Length; i++)
        {
            Vector3 a = p[i];
            Vector3 b = p[(i + 1) % p.Length];
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.layer = layer;
            wall.transform.SetParent(parent);
            wall.transform.position = (a + b) / 2f + Vector3.up;
            wall.transform.rotation = Quaternion.LookRotation(b - a);
            wall.transform.localScale = new Vector3(0.5f, 2f, Vector3.Distance(a, b) + 0.3f);
            wall.GetComponent<MeshRenderer>().enabled = false;
        }
    }

    // "x,y x,y ..." in picture pixels (1344 wide) -> places in the world
    public static Vector3[] Parse(string data)
    {
        string[] parts = data.Split(' ');
        Vector3[] result = new Vector3[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            string[] xy = parts[i].Split(',');
            result[i] = ToWorld(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
        }
        return result;
    }

    public static Vector2[] ToXZ(Vector3[] points)
    {
        Vector2[] result = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++) result[i] = new Vector2(points[i].x, points[i].z);
        return result;
    }

    static Vector3 ToWorld(float x, float y)
    {
        return new Vector3((x - 672f) * S, 0f, (378f - y) * S);
    }
}