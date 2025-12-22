$(document).ready(function () {
    // گرفتن توکن ضد جعل (Anti-Forgery)
    const token = $('input[name="__RequestVerificationToken"]').val();

    // مسیرهای امن Razor که باید از View مقداردهی بشن
    const urlUpdate = window.scheduleUrls?.updateUrl;
    const urlAdd = window.scheduleUrls?.addUrl;
    const urlConfirm = window.scheduleUrls?.confirmUrl;
    const scheduleId = window.scheduleUrls?.scheduleId;

    if (!urlUpdate || !urlAdd || !urlConfirm) {
        console.error("❌ schedule-edit.js: URLs not provided from Razor View!");
        return;
    }

    // 🟦 تغییر کاربر اختصاص داده‌شده
    $(".update-user").on("click", function () {
        const assignmentId = $(this).data("id");
        const userId = $(`.user-select[data-id='${assignmentId}']`).val();

        if (!userId) {
            showAlert("⚠️ Please select a user first.", "warning");
            return;
        }

        $.post(urlUpdate, {
            __RequestVerificationToken: token,
            assignmentId,
            userId
        })
            .done(res => {
                showAlert(res.message || "✅ Member updated successfully!", res.success ? "success" : "danger");
                if (res.success) location.reload();
            })
            .fail(() => showAlert("❌ Error updating member. Check connection or permissions.", "danger"));
    });

    // 🟩 افزودن کاربر جدید به نقش
    $(".add-btn").on("click", function () {
        const roleId = $(this).data("role");
        const userId = $(`.add-user[data-role='${roleId}']`).val();

        if (!userId) {
            showAlert("⚠️ Please select a member before adding.", "warning");
            return;
        }

        $.post(urlAdd, {
            __RequestVerificationToken: token,
            scheduleId,
            roleId,
            userId
        })
            .done(res => {
                showAlert(res.message || "✅ Member added successfully!", res.success ? "success" : "danger");
                if (res.success) location.reload();
            })
            .fail(() => showAlert("❌ Error adding member. Please try again.", "danger"));
    });

    // 🟨 تأیید و ارسال اطلاعیه
    $("#confirmBtn").on("click", function () {
        if (!confirm("Confirm this schedule and notify members?")) return;

        $.post(urlConfirm, {
            __RequestVerificationToken: token,
            id: scheduleId
        })
            .done(res => {
                showAlert(res.message || "✅ Schedule confirmed successfully!", res.success ? "success" : "danger");
                if (res.success) setTimeout(() => location.reload(), 1500);
            })
            .fail(() => showAlert("❌ Error confirming schedule.", "danger"));
    });
    $(".remove-assignment").click(function () {
    if (!confirm("Remove this member from the schedule?")) return;

    const id = $(this).data("id");
    $.post("/Admin/ChurchSchedules/RemoveAssignment", { id })
        .done(res => alert(res.message))
        .fail(() => alert("❌ Error removing member."));
});

$(".remove-role").click(function () {
    if (!confirm("Remove this role and all members?")) return;

    const roleId = $(this).data("role");
    const scheduleId = "@Model.Id";

    $.post("/Admin/ChurchSchedules/RemoveRoleFromSchedule", { scheduleId, roleId })
        .done(res => alert(res.message))
        .fail(() => alert("❌ Error removing role."));
});

$("#deleteSchedule").click(function () {
    if (!confirm("⚠️ This will delete the entire schedule! Continue?")) return;

    $.post("/Admin/ChurchSchedules/DeleteSchedule", { id: "@Model.Id" })
        .done(res => {
            alert(res.message);
            if (res.success) window.location.href = "/Admin/ChurchSchedules";
        })
        .fail(() => alert("❌ Error deleting schedule."));
});
    ///

    $(".remove-assignment").click(function () {
        if (!confirm("Remove this member from the schedule?")) return;

        const id = $(this).data("id");
        $.post("/Admin/ChurchSchedules/RemoveAssignment", { id })
            .done(res => alert(res.message))
            .fail(() => alert("❌ Error removing member."));
    });

    $(".remove-role").click(function () {
        if (!confirm("Remove this role and all members?")) return;

        const roleId = $(this).data("role");
        const scheduleId = "@Model.Id";

        $.post("/Admin/ChurchSchedules/RemoveRoleFromSchedule", { scheduleId, roleId })
            .done(res => alert(res.message))
            .fail(() => alert("❌ Error removing role."));
    });

    $("#deleteSchedule").click(function () {
        if (!confirm("⚠️ This will delete the entire schedule! Continue?")) return;

        $.post("/Admin/ChurchSchedules/DeleteSchedule", { id: "@Model.Id" })
            .done(res => {
                alert(res.message);
                if (res.success) window.location.href = "/Admin/ChurchSchedules";
            })
            .fail(() => alert("❌ Error deleting schedule."));
    });

    // 🔔 تابع نمایش هشدار با استایل بوت‌استرپ
    function showAlert(message, type = "info") {
        const alertBox = $(`
            <div class="alert alert-${type} alert-dismissible fade show shadow-sm position-fixed top-0 start-50 translate-middle-x mt-3"
                 style="z-index: 2000; min-width: 300px; text-align: center;">
                ${message}
                <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
            </div>
        `);
        $("body").append(alertBox);
        setTimeout(() => alertBox.alert("close"), 4000);
    }

});
