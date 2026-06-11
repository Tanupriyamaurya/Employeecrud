// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", function () {

    var csvFile = document.getElementById("csvFile");

    if (csvFile) {

        csvFile.addEventListener("change", function () {

            var file = this.files[0];

            if (file) {

                var ext = file.name.split('.').pop().toLowerCase();

                if (ext !== "csv") {

                    alert("Only CSV files allowed");

                    this.value = "";
                }
            }
        });
    }
});
<script>
    document.getElementById("uploadForm")
    .addEventListener("submit", function (e) {

    var file = document.getElementById("csvFile").value;

    if (file === "") {
        alert("Please select a file.");

    e.preventDefault(); // Stop form submission
    return false;
    }
});
</script>