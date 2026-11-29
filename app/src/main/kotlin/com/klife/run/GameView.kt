package com.klife.run

import android.content.Context
import android.content.SharedPreferences
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.Paint
import android.graphics.RectF
import android.view.MotionEvent
import android.view.SurfaceHolder
import android.view.SurfaceView

class GameView(context: Context) : SurfaceView(context), SurfaceHolder.Callback {

    private val prefs: SharedPreferences =
        context.getSharedPreferences("klife", Context.MODE_PRIVATE)

    @Volatile private var running = false
    @Volatile private var paused = false
    private var thread: GameThread? = null

    // Game state
    private enum class State { RUNNING, GAME_OVER }
    private var state = State.RUNNING

    // Dimensions (set on surface size change)
    private var w = 0
    private var h = 0
    private val laneCount = 3
    private var laneWidth = 0f
    private var laneCenters = FloatArray(3)

    // Player
    private var playerLane = 1
    private var playerX = 0f
    private var playerY = 0f
    private var playerW = 0f
    private var playerH = 0f
    private var jumpOffset = 0f
    private var jumpVel = 0f
    private var jumping = false
    private val gravity = 1800f
    private val jumpSpeed = 900f

    // Obstacles
    private data class Obstacle(var lane: Int, var y: Float, val type: Int, val width: Float, val height: Float)
    private val obstacles = mutableListOf<Obstacle>()
    private var spawnTimer = 0f
    private var spawnInterval = 1.6f

    // Difficulty
    private var speed = 420f
    private var elapsed = 0f

    // Score
    private var score = 0f
    private var highScore = 0

    // Touch
    private var touchDownX = 0f
    private var touchDownY = 0f
    private var touchDownTime = 0L

    // Paints
    private val bgPaint = Paint().apply { color = Color.rgb(8, 12, 28) }
    private val roadPaint = Paint().apply { color = Color.rgb(30, 34, 48) }
    private val linePaint = Paint().apply { color = Color.rgb(90, 95, 110); strokeWidth = 4f }
    private val playerPaint = Paint().apply { color = Color.rgb(255, 200, 60) }
    private val lowPaint = Paint().apply { color = Color.rgb(180, 90, 40) }
    private val highPaint = Paint().apply { color = Color.rgb(200, 50, 50) }
    private val textPaint = Paint().apply {
        color = Color.WHITE; textSize = 48f; isAntiAlias = true
    }
    private val smallPaint = Paint().apply {
        color = Color.rgb(200, 200, 200); textSize = 36f; isAntiAlias = true
    }
    private val overlayPaint = Paint().apply { color = Color.argb(180, 0, 0, 0) }
    private val gameOverPaint = Paint().apply {
        color = Color.WHITE; textSize = 72f; isAntiAlias = true; textAlign = Paint.Align.CENTER
    }

    init {
        holder.addCallback(this)
        highScore = prefs.getInt("highscore", 0)
    }

    override fun surfaceCreated(holder: SurfaceHolder) {
        running = true
        thread = GameThread(holder).also { it.start() }
    }

    override fun surfaceChanged(holder: SurfaceHolder, format: Int, width: Int, height: Int) {
        w = width; h = height
        laneWidth = w / laneCount.toFloat()
        for (i in 0 until laneCount) laneCenters[i] = (i + 0.5f) * laneWidth
        playerW = laneWidth * 0.28f
        playerH = h * 0.09f
        playerY = h * 0.82f
        playerX = laneCenters[playerLane]
    }

    override fun surfaceDestroyed(holder: SurfaceHolder) {
        running = false
        var retry = true
        while (retry) {
            try { thread?.join(); retry = false } catch (_: InterruptedException) { }
        }
        thread = null
    }

    fun pause() { paused = true }
    fun resume() { paused = false }

    private inner class GameThread(private val surfaceHolder: SurfaceHolder) : Thread() {
        override fun run() {
            var last = System.nanoTime()
            while (running) {
                val now = System.nanoTime()
                var dt = (now - last) / 1_000_000_000f
                last = now
                if (dt > 0.05f) dt = 0.05f
                if (!paused) {
                    update(dt)
                }
                drawFrame()
                try { sleep(16) } catch (_: InterruptedException) { }
            }
        }
    }

    private fun update(dt: Float) {
        if (state != State.RUNNING) return
        elapsed += dt
        speed = 420f + elapsed * 6f
        if (speed > 900f) speed = 900f
        spawnInterval = (1.6f - elapsed * 0.04f).coerceIn(0.6f, 1.6f)

        // Jump physics
        if (jumping) {
            jumpOffset += jumpVel * dt
            jumpVel += gravity * dt
            if (jumpOffset >= 0f) {
                jumpOffset = 0f
                jumping = false
                jumpVel = 0f
            }
        }

        // Player x lerp
        val target = laneCenters[playerLane]
        playerX += (target - playerX) * (12f * dt).coerceAtMost(1f)

        // Spawn obstacles
        spawnTimer += dt
        if (spawnTimer >= spawnInterval) {
            spawnTimer = 0f
            val lane = (0..2).random()
            val high = Math.random() < 0.35
            if (high) {
                obstacles.add(Obstacle(lane, -h * 0.12f, 1, laneWidth * 0.3f, h * 0.16f))
            } else {
                obstacles.add(Obstacle(lane, -h * 0.08f, 0, laneWidth * 0.3f, h * 0.07f))
            }
        }

        // Move obstacles
        val it = obstacles.iterator()
        while (it.hasNext()) {
            val o = it.next()
            o.y += speed * dt
            // Collision
            if (o.lane == playerLane) {
                val playerCenterY = playerY - playerH / 2f + jumpOffset
                val dy = Math.abs(o.y + o.height / 2f - playerCenterY)
                val threshold = (playerH + o.height) / 2f * 0.85f
                if (dy < threshold) {
                    if (o.type == 0 && jumpOffset < -o.height * 0.6f) {
                        // jumped over low obstacle
                    } else {
                        gameOver()
                        return
                    }
                }
            }
            if (o.y > h + 100f) it.remove()
        }

        score += dt * 10f
    }

    private fun gameOver() {
        state = State.GAME_OVER
        val s = score.toInt()
        if (s > highScore) {
            highScore = s
            prefs.edit().putInt("highscore", highScore).apply()
        }
    }

    private fun restart() {
        obstacles.clear()
        score = 0f
        elapsed = 0f
        speed = 420f
        spawnTimer = 0f
        spawnInterval = 1.6f
        playerLane = 1
        jumpOffset = 0f
        jumping = false
        jumpVel = 0f
        state = State.RUNNING
    }

    private fun drawFrame() {
        val canvas: Canvas = holder.lockCanvas() ?: return
        try {
            renderScene(canvas)
        } finally {
            holder.unlockCanvasAndPost(canvas)
        }
    }

    private fun renderScene(canvas: Canvas) {
        // Background
        canvas.drawRect(0f, 0f, w.toFloat(), h.toFloat(), bgPaint)

        // Road
        val roadLeft = laneWidth * 0.05f
        val roadRight = w - roadLeft
        canvas.drawRect(roadLeft, 0f, roadRight, h.toFloat(), roadPaint)
        // Lane dividers
        for (i in 1 until laneCount) {
            val x = i * laneWidth
            var yy = 0f
            while (yy < h) {
                canvas.drawLine(x, yy, x, yy + 30f, linePaint)
                yy += 60f
            }
        }

        // Obstacles
        for (o in obstacles) {
            val x = laneCenters[o.lane]
            val rect = RectF(x - o.width / 2f, o.y, x + o.width / 2f, o.y + o.height)
            val paint = if (o.type == 0) lowPaint else highPaint
            canvas.drawRoundRect(rect, 12f, 12f, paint)
        }

        // Player
        val px = playerX
        val py = playerY + jumpOffset
        val prect = RectF(px - playerW / 2f, py - playerH, px + playerW / 2f, py)
        canvas.drawRoundRect(prect, 16f, 16f, playerPaint)

        // HUD
        textPaint.textAlign = Paint.Align.LEFT
        canvas.drawText("Score: ${score.toInt()}", 24f, 60f, textPaint)
        smallPaint.textAlign = Paint.Align.RIGHT
        canvas.drawText("Best: $highScore", w - 24f, 60f, smallPaint)

        // Game over overlay
        if (state == State.GAME_OVER) {
            canvas.drawRect(0f, 0f, w.toFloat(), h.toFloat(), overlayPaint)
            gameOverPaint.textAlign = Paint.Align.CENTER
            canvas.drawText("GAME OVER", w / 2f, h / 2f - 60f, gameOverPaint)
            smallPaint.textAlign = Paint.Align.CENTER
            smallPaint.textSize = 44f
            canvas.drawText("Score: ${score.toInt()}   Best: $highScore", w / 2f, h / 2f + 10f, smallPaint)
            smallPaint.textSize = 36f
            canvas.drawText("Touche pour rejouer", w / 2f, h / 2f + 90f, smallPaint)
        }
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        when (event.action) {
            MotionEvent.ACTION_DOWN -> {
                touchDownX = event.x
                touchDownY = event.y
                touchDownTime = System.currentTimeMillis()
            }
            MotionEvent.ACTION_UP -> {
                val dx = event.x - touchDownX
                val dy = event.y - touchDownY
                val dt = System.currentTimeMillis() - touchDownTime
                if (state == State.GAME_OVER) {
                    restart()
                    return true
                }
                if (Math.abs(dx) > Math.abs(dy) && Math.abs(dx) > 60f) {
                    if (dx > 0) playerLane = (playerLane + 1).coerceAtMost(2)
                    else playerLane = (playerLane - 1).coerceAtLeast(0)
                } else if (dy < -60f || dt < 250) {
                    if (!jumping) {
                        jumping = true
                        jumpVel = -jumpSpeed
                    }
                }
            }
        }
        return true
    }
}
