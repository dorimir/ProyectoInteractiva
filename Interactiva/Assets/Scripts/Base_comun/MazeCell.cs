using UnityEngine;
using MazeAI;

// Una casilla del laberinto. Su TAG decide el tipo de casilla:
//   Suelo, Inicio, Agujero, Muro, Meta
// Al cambiar el tag en el Inspector, el sprite se actualiza solo,
// y el MazeRunner usa ese laberinto al darle a Play.
[ExecuteAlways]
public class MazeCell : MonoBehaviour
{
    public static readonly string[] Tags = { "Suelo", "Inicio", "Agujero", "Muro", "Meta" };   // mismo orden que los valores 0..4

    public int row, column;
    public SpriteRenderer item;     // sprite que va encima del suelo (agujero, muro, meta, inicio)
    string lastTag;

    public static int TagToValue(string tag)
    {
        int v = System.Array.IndexOf(Tags, tag);
        return v < 0 ? 0 : v;       // cualquier otro tag cuenta como suelo
    }

    void Update()
    {
        if (gameObject.tag != lastTag) Refresh();
    }

#if UNITY_EDITOR
    // En el editor (sin Play) se actualiza en cuanto cambias el tag en el Inspector
    void OnEnable()
    {
        UnityEditor.ObjectChangeEvents.changesPublished += OnEditorChange;
        Refresh();
    }
    void OnDisable() => UnityEditor.ObjectChangeEvents.changesPublished -= OnEditorChange;

    void OnEditorChange(ref UnityEditor.ObjectChangeEventStream stream)
    {
        if (this != null && gameObject.tag != lastTag) Refresh();
    }
#endif

    public void Refresh()
    {
        lastTag = gameObject.tag;
        var runner = GetComponentInParent<MazeRunner>();
        if (runner == null || item == null) return;
        item.sprite = runner.SpriteForValue(TagToValue(lastTag));
        item.enabled = item.sprite != null;
        if (item.sprite != null)
        {
            Vector2 size = item.sprite.bounds.size;
            float k = runner.cellSize / Mathf.Max(size.x, size.y) / transform.localScale.x;
            item.transform.localScale = new Vector3(k, k, 1);
        }
    }
}

namespace MazeAI
{
    // Laberinto leido de las casillas (tags) de la escena
    public class MazeFromBoard : Maze
    {
        public MazeFromBoard(int[,] cells)
        {
            this.cells = cells;
            number_rows = cells.GetLength(0);
            number_columns = cells.GetLength(1);
        }

        public override Maze Clone() => new MazeFromBoard((int[,])cells.Clone());

        public override string ToString() => "MazeFromBoard";
    }
}
