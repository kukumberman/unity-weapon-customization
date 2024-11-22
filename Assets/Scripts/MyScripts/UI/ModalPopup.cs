using System;
using ImGuiNET;
using UnityEngine;

public class ModalPopup
{
    public bool IsActive;
    public string Name;
    public string Text;
    public Action ConfirmAction;

    public void Render()
    {
        var windowFlags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove;

        if (IsActive)
        {
            ImGui.OpenPopup(Name);

            var position = ImGui.GetMainViewport().GetCenter();
            ImGui.SetNextWindowPos(position, ImGuiCond.Always, new Vector2(0.5f, 0.5f));
        }

        if (ImGui.BeginPopupModal(Name, ref IsActive, windowFlags))
        {
            var fontSize = ImGui.GetFontSize();
            ImGui.PushTextWrapPos(fontSize * 30f);

            ImGui.Text(Text);

            ImGui.Separator();

            var buttonSize = new Vector2(fontSize * 10f, 0);

            if (ImGui.Button("Cancel", buttonSize))
            {
                ImGui.CloseCurrentPopup();
                IsActive = false;
            }

            ImGui.SameLine();

            if (ImGui.Button("Confirm", buttonSize))
            {
                ImGui.CloseCurrentPopup();
                IsActive = false;

                ConfirmAction.Invoke();
                ConfirmAction = null;
            }

            ImGui.EndPopup();
        }
    }
}
