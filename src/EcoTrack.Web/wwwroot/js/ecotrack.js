window.ecoTrack = (function () {
    const charts = new Map();

    function getTheme() {
        return document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
    }

    function setTheme(theme) {
        const normalized = theme === 'dark' ? 'dark' : 'light';
        document.documentElement.setAttribute('data-theme', normalized);
        try {
            localStorage.setItem('ecotrack-theme', normalized);
        } catch (_) {
            // Ignorar se armazenamento local estiver bloqueado
        }
        refreshAllChartsTheme();
        return normalized;
    }

    function getChartPalette() {
        const dark = getTheme() === 'dark';
        return {
            text: dark ? '#CBD5E1' : '#334155',
            muted: dark ? '#94A3B8' : '#64748B',
            grid: dark ? 'rgba(148, 163, 184, 0.12)' : 'rgba(15, 23, 42, 0.08)',
            tooltipBg: dark ? '#0F172A' : '#052E24',
            tooltipBorder: dark ? '#334155' : '#065F46',
            tooltipText: '#F8FAFC',
            surface: dark ? '#111A22' : '#FFFFFF'
        };
    }

    const ptBrFormatter = new Intl.NumberFormat('pt-BR', {
        maximumFractionDigits: 2
    });

    function formatValue(val, unit) {
        if (typeof val !== 'number' || Number.isNaN(val)) return String(val ?? '');
        const formatted = ptBrFormatter.format(val);
        return unit ? `${formatted} ${unit}` : formatted;
    }

    function applyThemeToConfig(config, unit) {
        const palette = getChartPalette();
        const isPieLike = config.type === 'doughnut' || config.type === 'pie';

        config.options = config.options || {};
        config.options.responsive = true;
        config.options.maintainAspectRatio = false;
        config.options.animation = window.matchMedia('(prefers-reduced-motion: reduce)').matches
            ? false
            : { duration: 420 };

        config.options.plugins = config.options.plugins || {};
        config.options.plugins.legend = Object.assign(
            {
                display: true,
                position: isPieLike ? 'bottom' : 'top',
                labels: {
                    color: palette.text,
                    usePointStyle: true,
                    pointStyle: 'circle',
                    boxWidth: 8,
                    padding: 16,
                    font: {
                        family: "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif",
                        size: 12,
                        weight: '500'
                    }
                }
            },
            config.options.plugins.legend || {}
        );
        if (config.options.plugins.legend.labels) {
            config.options.plugins.legend.labels.color = palette.text;
        }

        config.options.plugins.tooltip = {
            backgroundColor: palette.tooltipBg,
            borderColor: palette.tooltipBorder,
            borderWidth: 1,
            titleColor: palette.tooltipText,
            bodyColor: palette.tooltipText,
            padding: 12,
            cornerRadius: 8,
            displayColors: true,
            callbacks: {
                label: function (ctx) {
                    const label = ctx.dataset.label ? `${ctx.dataset.label}: ` : (ctx.label ? `${ctx.label}: ` : '');
                    const raw = typeof ctx.parsed === 'object'
                        ? (config.options.indexAxis === 'y' ? ctx.parsed.x : ctx.parsed.y)
                        : ctx.parsed;
                    return `${label}${formatValue(raw, unit)}`;
                }
            }
        };

        if (isPieLike && Array.isArray(config.data?.datasets)) {
            config.data.datasets.forEach(ds => {
                ds.borderColor = palette.surface;
                ds.borderWidth = 2;
            });
        }

        if (!isPieLike) {
            const existingScales = config.options.scales || {};
            const isHorizontal = config.options.indexAxis === 'y';
            config.options.scales = {
                x: Object.assign(
                    {
                        grid: { color: isHorizontal ? palette.grid : 'transparent', drawBorder: false },
                        ticks: {
                            color: palette.muted,
                            font: { family: "'Inter', sans-serif", size: 11 }
                        }
                    },
                    existingScales.x || {}
                ),
                y: Object.assign(
                    {
                        beginAtZero: true,
                        grid: { color: isHorizontal ? 'transparent' : palette.grid, drawBorder: false },
                        ticks: {
                            color: palette.muted,
                            font: { family: "'Inter', sans-serif", size: 11 }
                        }
                    },
                    existingScales.y || {}
                )
            };
        }

        return config;
    }

    function renderChart(canvasId, config, unit) {
        const canvas = document.getElementById(canvasId);
        if (!canvas || typeof Chart === 'undefined') {
            return false;
        }

        destroyChart(canvasId);

        const prepared = applyThemeToConfig(config, unit || '');
        const instance = new Chart(canvas.getContext('2d'), prepared);
        charts.set(canvasId, { instance, unit: unit || '' });
        return true;
    }

    function destroyChart(canvasId) {
        const entry = charts.get(canvasId);
        if (entry && entry.instance) {
            entry.instance.destroy();
        }
        charts.delete(canvasId);
    }

    function refreshAllChartsTheme() {
        const palette = getChartPalette();
        charts.forEach(({ instance }) => {
            if (!instance) return;
            const isPieLike = instance.config.type === 'doughnut' || instance.config.type === 'pie';
            if (instance.options.plugins?.legend?.labels) {
                instance.options.plugins.legend.labels.color = palette.text;
            }
            if (instance.options.plugins?.tooltip) {
                instance.options.plugins.tooltip.backgroundColor = palette.tooltipBg;
                instance.options.plugins.tooltip.borderColor = palette.tooltipBorder;
            }
            if (isPieLike) {
                instance.data.datasets.forEach(ds => {
                    ds.borderColor = palette.surface;
                });
            } else if (instance.options.scales) {
                const isHorizontal = instance.options.indexAxis === 'y';
                if (instance.options.scales.x) {
                    instance.options.scales.x.ticks.color = palette.muted;
                    instance.options.scales.x.grid.color = isHorizontal ? palette.grid : 'transparent';
                }
                if (instance.options.scales.y) {
                    instance.options.scales.y.ticks.color = palette.muted;
                    instance.options.scales.y.grid.color = isHorizontal ? 'transparent' : palette.grid;
                }
            }
            instance.update('none');
        });
    }

    return {
        getTheme,
        setTheme,
        renderChart,
        destroyChart
    };
})();
