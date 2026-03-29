(function ($) {
  function syncEditor($editor) {
    const targetId = $editor.data("target");
    const $source = $("#" + targetId);
    if ($source.length === 0) {
      return;
    }

    const html = $editor.html().trim();
    $source.val(html === "<br>" ? "" : html);
  }

  function initializeEditors(scope) {
    $(scope)
      .find(".js-rich-editor")
      .each(function () {
        const $editor = $(this);
        if ($editor.data("initialized")) {
          return;
        }

        $editor.data("initialized", true);
        syncEditor($editor);

        $editor.on("input blur", function () {
          syncEditor($editor);
        });

        $editor
          .closest(".rich-editor-shell")
          .find("[data-command]")
          .on("click", function () {
            const command = $(this).data("command");
            const value = $(this).data("value");
            $editor.trigger("focus");
            document.execCommand(command, false, value || null);
            syncEditor($editor);
          });
      });
  }

  function initializePosterPreview(scope) {
    $(scope)
      .find("input[type='file'][data-preview]")
      .each(function () {
        if ($(this).data("initialized")) {
          return;
        }

        $(this).data("initialized", true);
        $(this).on("change", function () {
          const previewSelector = $(this).data("preview");
          const preview = document.querySelector(previewSelector);
          if (!preview) {
            return;
          }

          const fallback = preview.querySelector(".poster-preview-fallback");
          const file = this.files && this.files[0];
          if (!file) {
            return;
          }

          const reader = new FileReader();
          reader.onload = function (event) {
            preview.style.backgroundImage = "url('" + event.target.result + "')";
            preview.classList.remove("is-empty");
            if (fallback) {
              fallback.classList.add("d-none");
            }
          };
          reader.readAsDataURL(file);
        });
      });
  }

  function submitMovieFilter($form) {
    $.ajax({
      url: $form.attr("action"),
      method: "GET",
      data: $form.serialize(),
      headers: {
        "X-Requested-With": "XMLHttpRequest"
      }
    }).done(function (html) {
      $("#movie-table-container").html(html);
    });
  }

  $(document).on("submit", ".js-movie-filter-form", function (event) {
    event.preventDefault();
    submitMovieFilter($(this));
  });

  $(document).on("change", ".js-auto-submit-filter", function () {
    const $form = $(this).closest("form");
    $form.find("input[name='Page']").val(1);
    $form.trigger("submit");
  });

  $(document).on("click", ".js-movie-page", function (event) {
    event.preventDefault();
    const href = $(this).attr("href");
    if (!href || $(this).closest(".page-item").hasClass("disabled")) {
      return;
    }

    $.ajax({
      url: href,
      method: "GET",
      headers: {
        "X-Requested-With": "XMLHttpRequest"
      }
    }).done(function (html) {
      $("#movie-table-container").html(html);
    });
  });

  $(document).on("submit", ".js-movie-form", function () {
    $(this)
      .find(".js-rich-editor")
      .each(function () {
        syncEditor($(this));
      });
  });

  $(function () {
    initializeEditors(document);
    initializePosterPreview(document);
  });
})(jQuery);
