using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreatePrivetSergeyScreen
{
    [MenuItem("Sergey/Create Привет Сергей Screen")]
    public static void CreateScreen()
    {
        GameObject canvasObject = GreetingScreen.Create();
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Привет Сергей screen");

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.055f, 0.075f, 0.12f);
            EditorUtility.SetDirty(mainCamera);
        }

        Selection.activeGameObject = canvasObject.transform.Find("Greeting").gameObject;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "Готово!",
            "Экран «Привет Сергей» создан. Сохрани сцену через File → Save (или Cmd+S).",
            "Отлично"
        );
    }
}
